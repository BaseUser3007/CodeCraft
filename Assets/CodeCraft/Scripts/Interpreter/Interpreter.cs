using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CodeCraft.World;

namespace CodeCraft.Interpreter
{
    /// <summary>
    /// Корутинный интерпретатор. Обходит AST, исполняя инструкции
    /// и приостанавливаясь (yield) на каждой «долгой» игровой команде
    /// (move, turn, pickup) — это даёт пошаговую визуализацию.
    ///
    /// Архитектура исполнения:
    ///   Все методы Eval*/Exec* — корутины (IEnumerator).
    ///   Возвращаемое значение выражения кладётся в поле _result,
    ///   откуда его читает вызывающий код. Это упрощает реализацию:
    ///   нам не нужны ни Task, ни generics-обёртки над IEnumerator.
    /// </summary>
    public sealed class Interpreter
    {
        // --- внешние зависимости ---
        private readonly PlayerController _player;
        private readonly GridWorld _world;
        private readonly Action<string> _log;
        private readonly Action<int> _onLine;
        private readonly Func<float> _stepDelay;   // делегат, чтобы скорость менялась на лету

        // --- состояние исполнения ---
        private object _result;
        private bool _returning;
        private bool _aborted;
        private int _safetyCounter;
        private const int SafetyLimit = 50000;

        // --- метрики (видны UI) ---
        public int Steps { get; private set; }
        public bool Aborted => _aborted;

        public Interpreter(
            PlayerController player,
            GridWorld world,
            Action<string> log,
            Action<int> onLine,
            Func<float> stepDelay)
        {
            _player = player;
            _world = world;
            _log = log;
            _onLine = onLine;
            _stepDelay = stepDelay;
        }

        public void Abort() { _aborted = true; }

        /// <summary>
        /// Точка входа. Запускается из GameManager через StartCoroutine().
        /// </summary>
        public IEnumerator Run(BlockStmt program, Action onComplete)
        {
            var env = new Environment();
            RegisterBuiltins(env);

            // Первый проход: объявляем все функции (даёт возможность вызывать их
            // до объявления, как в JS — это удобнее для учебных задач).
            foreach (var stmt in program.Statements)
                if (stmt is FunctionDecl fd)
                    env.Define(fd.Name, new UserFunc(fd, env));

            // Основной проход: исполняем все инструкции верхнего уровня.
            foreach (var stmt in program.Statements)
            {
                if (stmt is FunctionDecl) continue;
                var iter = ExecStmt(stmt, env);
                while (TryStep(iter, out var current))
                {
                    if (current is YieldInstruction yi) yield return yi;
                    else if (current is CustomYieldInstruction cy) yield return cy;
                    else if (current != null) yield return current;
                    if (_aborted) { _log("[Прервано]"); onComplete?.Invoke(); yield break; }
                }
                if (_aborted || _returning) break;
            }
            onComplete?.Invoke();
        }

        /// <summary>
        /// Безопасный шаг по итератору с защитой от бесконечной рекурсии
        /// без yield (например, while(true){} без действий).
        /// </summary>
        private bool TryStep(IEnumerator it, out object current)
        {
            current = null;
            if (++_safetyCounter > SafetyLimit)
                throw new RuntimeError("Превышен лимит шагов выполнения (возможно, бесконечный цикл)");
            try
            {
                if (!it.MoveNext()) return false;
                current = it.Current;
                return true;
            }
            catch (RuntimeError re)
            {
                _log("[Ошибка] " + re.ToString());
                _aborted = true;
                return false;
            }
            catch (Exception ex)
            {
                _log("[Внутренняя ошибка] " + ex.Message);
                _aborted = true;
                return false;
            }
        }

        // ====================================================================
        // ИСПОЛНЕНИЕ ИНСТРУКЦИЙ
        // ====================================================================

        private IEnumerator ExecStmt(StmtNode stmt, Environment env)
        {
            if (_aborted || _returning) yield break;
            _onLine?.Invoke(stmt.Line);

            switch (stmt)
            {
                case ExprStmt es:
                {
                    var it = Eval(es.Expression, env);
                    while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    break;
                }
                case LetStmt ls:
                {
                    object value = null;
                    if (ls.Initializer != null)
                    {
                        var it = Eval(ls.Initializer, env);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                        value = _result;
                    }
                    env.Define(ls.Name, value);
                    break;
                }
                case BlockStmt bs:
                {
                    var inner = new Environment(env);
                    foreach (var s in bs.Statements)
                    {
                        var it = ExecStmt(s, inner);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                        if (_aborted || _returning) yield break;
                    }
                    break;
                }
                case IfStmt ifs:
                {
                    var it = Eval(ifs.Condition, env);
                    while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    if (IsTruthy(_result))
                    {
                        var b = ExecStmt(ifs.Then, env);
                        while (TryStep(b, out var c)) { if (c != null) yield return c; }
                    }
                    else if (ifs.Else != null)
                    {
                        var b = ExecStmt(ifs.Else, env);
                        while (TryStep(b, out var c)) { if (c != null) yield return c; }
                    }
                    break;
                }
                case WhileStmt ws:
                {
                    int loopSafety = 0;
                    while (true)
                    {
                        if (++loopSafety > 10000)
                            throw new RuntimeError("Слишком много итераций while-цикла", ws.Line);
                        var ec = Eval(ws.Condition, env);
                        while (TryStep(ec, out var c)) { if (c != null) yield return c; }
                        if (!IsTruthy(_result)) break;
                        var b = ExecStmt(ws.Body, env);
                        while (TryStep(b, out var c)) { if (c != null) yield return c; }
                        if (_aborted || _returning) yield break;
                    }
                    break;
                }
                case RepeatStmt rs:
                {
                    var ec = Eval(rs.Count, env);
                    while (TryStep(ec, out var c)) { if (c != null) yield return c; }
                    int n = (int)Math.Round(ToNumber(_result, rs.Line));
                    if (n < 0) throw new RuntimeError("repeat: количество не может быть отрицательным", rs.Line);
                    for (int i = 0; i < n; i++)
                    {
                        var b = ExecStmt(rs.Body, env);
                        while (TryStep(b, out var c)) { if (c != null) yield return c; }
                        if (_aborted || _returning) yield break;
                    }
                    break;
                }
                case ForStmt fs:
                {
                    var scope = new Environment(env);
                    if (fs.Init != null)
                    {
                        var it = ExecStmt(fs.Init, scope);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    }
                    int loopSafety = 0;
                    while (true)
                    {
                        if (++loopSafety > 10000)
                            throw new RuntimeError("Слишком много итераций for-цикла", fs.Line);
                        if (fs.Condition != null)
                        {
                            var ec = Eval(fs.Condition, scope);
                            while (TryStep(ec, out var c)) { if (c != null) yield return c; }
                            if (!IsTruthy(_result)) break;
                        }
                        var b = ExecStmt(fs.Body, scope);
                        while (TryStep(b, out var c)) { if (c != null) yield return c; }
                        if (_aborted || _returning) yield break;
                        if (fs.Step != null)
                        {
                            var st = Eval(fs.Step, scope);
                            while (TryStep(st, out var c)) { if (c != null) yield return c; }
                        }
                    }
                    break;
                }
                case FunctionDecl fd:
                {
                    env.Define(fd.Name, new UserFunc(fd, env));
                    break;
                }
                case ReturnStmt ret:
                {
                    if (ret.Value != null)
                    {
                        var it = Eval(ret.Value, env);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    }
                    else _result = null;
                    _returning = true;
                    yield break;
                }
            }
        }

        // ====================================================================
        // ВЫЧИСЛЕНИЕ ВЫРАЖЕНИЙ
        // ====================================================================

        private IEnumerator Eval(ExprNode expr, Environment env)
        {
            if (_aborted) yield break;

            switch (expr)
            {
                case LiteralExpr lit:
                    _result = lit.Value;
                    yield break;

                case IdentExpr id:
                    _result = env.Get(id.Name, id.Line);
                    yield break;

                case AssignExpr ae:
                {
                    var it = Eval(ae.Value, env);
                    while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    env.Assign(ae.Name, _result);
                    yield break;
                }

                case UnaryExpr ue:
                {
                    var it = Eval(ue.Operand, env);
                    while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    if (ue.Op == "!") _result = !IsTruthy(_result);
                    else if (ue.Op == "-") _result = -ToNumber(_result, ue.Line);
                    else throw new RuntimeError($"Неизвестный унарный оператор '{ue.Op}'", ue.Line);
                    yield break;
                }

                case BinaryExpr be:
                {
                    // Короткое замыкание для && и ||
                    if (be.Op == "&&" || be.Op == "||")
                    {
                        var l = Eval(be.Left, env);
                        while (TryStep(l, out var c)) { if (c != null) yield return c; }
                        bool leftBool = IsTruthy(_result);
                        if (be.Op == "&&" && !leftBool) { _result = false; yield break; }
                        if (be.Op == "||" && leftBool)  { _result = true;  yield break; }
                        var r = Eval(be.Right, env);
                        while (TryStep(r, out var c)) { if (c != null) yield return c; }
                        _result = IsTruthy(_result);
                        yield break;
                    }

                    var le = Eval(be.Left, env);
                    while (TryStep(le, out var c1)) { if (c1 != null) yield return c1; }
                    object left = _result;
                    var re = Eval(be.Right, env);
                    while (TryStep(re, out var c2)) { if (c2 != null) yield return c2; }
                    object right = _result;
                    _result = ApplyBinary(be.Op, left, right, be.Line);
                    yield break;
                }

                case CallExpr ce:
                {
                    var args = new List<object>();
                    foreach (var a in ce.Args)
                    {
                        var it = Eval(a, env);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                        args.Add(_result);
                    }
                    object callee = env.Get(ce.Callee, ce.Line);
                    if (callee is BuiltinFunc bf)
                    {
                        var it = bf.Invoke(args, ce.Line);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    }
                    else if (callee is UserFunc uf)
                    {
                        var it = CallUserFunc(uf, args, ce.Line);
                        while (TryStep(it, out var c)) { if (c != null) yield return c; }
                    }
                    else throw new RuntimeError($"'{ce.Callee}' — не функция", ce.Line);
                    yield break;
                }
            }
        }

        private IEnumerator CallUserFunc(UserFunc fn, List<object> args, int line)
        {
            var inner = new Environment(fn.Closure);
            for (int i = 0; i < fn.Decl.Parameters.Count; i++)
                inner.Define(fn.Decl.Parameters[i], i < args.Count ? args[i] : null);

            bool savedReturning = _returning;
            _returning = false;
            object savedResult = _result;
            _result = null;

            var it = ExecStmt(fn.Decl.Body, inner);
            while (TryStep(it, out var c)) { if (c != null) yield return c; }

            _returning = savedReturning;
            // _result уже содержит возвращённое значение, либо null
        }

        // ====================================================================
        // ВСТРОЕННЫЕ ФУНКЦИИ (игровые команды)
        // ====================================================================

        private void RegisterBuiltins(Environment env)
        {
            // Действия (требуют времени → yield WaitForSeconds)
            env.Define("move",       new BuiltinFunc(ActionMove));
            env.Define("turnRight",  new BuiltinFunc(ActionTurnRight));
            env.Define("turnLeft",   new BuiltinFunc(ActionTurnLeft));
            env.Define("pickup",     new BuiltinFunc(ActionPickup));
            env.Define("say",        new BuiltinFunc(ActionSay));

            // Сенсоры (мгновенные)
            env.Define("isWall",     new BuiltinFunc(SensorIsWall));
            env.Define("isGem",      new BuiltinFunc(SensorIsGem));
            env.Define("isGoal",     new BuiltinFunc(SensorIsGoal));
        }

        private IEnumerator ActionMove(List<object> args, int line)
        {
            if (_world.IsWallInFront(_player))
            {
                _log("[Ошибка] Стена впереди — move() невозможен");
                _aborted = true;
                yield break;
            }
            Steps++;
            yield return _player.AnimateMove(_stepDelay());
            _result = null;
        }

        private IEnumerator ActionTurnRight(List<object> args, int line)
        {
            yield return _player.AnimateTurn(+1, _stepDelay() * 0.5f);
            _result = null;
        }

        private IEnumerator ActionTurnLeft(List<object> args, int line)
        {
            yield return _player.AnimateTurn(-1, _stepDelay() * 0.5f);
            _result = null;
        }

        private IEnumerator ActionPickup(List<object> args, int line)
        {
            bool ok = _world.TryPickup(_player.Position);
            if (ok) _log("✦ Кристалл собран");
            else _log("[Предупреждение] Здесь нет кристалла");
            yield return new WaitForSeconds(_stepDelay() * 0.3f);
            _result = null;
        }

        private IEnumerator ActionSay(List<object> args, int line)
        {
            string msg = args.Count > 0 ? Stringify(args[0]) : "";
            _log("» " + msg);
            yield return null;
            _result = null;
        }

        private IEnumerator SensorIsWall(List<object> args, int line)
        {
            _result = _world.IsWallInFront(_player);
            yield break;
        }

        private IEnumerator SensorIsGem(List<object> args, int line)
        {
            _result = _world.HasGemAt(_player.Position);
            yield break;
        }

        private IEnumerator SensorIsGoal(List<object> args, int line)
        {
            _result = _world.IsGoalAt(_player.Position);
            yield break;
        }

        // ====================================================================
        // УТИЛИТЫ ТИПОВ
        // ====================================================================

        public static bool IsTruthy(object v)
        {
            if (v == null) return false;
            if (v is bool b) return b;
            if (v is double d) return d != 0;
            if (v is string s) return s.Length > 0;
            return true;
        }

        public static double ToNumber(object v, int line)
        {
            if (v is double d) return d;
            if (v is bool b)   return b ? 1 : 0;
            if (v is string s && double.TryParse(s, out var n)) return n;
            throw new RuntimeError($"Ожидалось число, получено: {Stringify(v)}", line);
        }

        public static string Stringify(object v)
        {
            if (v == null) return "null";
            if (v is bool b) return b ? "true" : "false";
            if (v is double d)
            {
                if (d == Math.Floor(d) && !double.IsInfinity(d)) return ((long)d).ToString();
                return d.ToString(System.Globalization.CultureInfo.InvariantCulture);
            }
            return v.ToString();
        }

        private static object ApplyBinary(string op, object l, object r, int line)
        {
            switch (op)
            {
                case "+":
                    if (l is string || r is string) return Stringify(l) + Stringify(r);
                    return ToNumber(l, line) + ToNumber(r, line);
                case "-": return ToNumber(l, line) - ToNumber(r, line);
                case "*": return ToNumber(l, line) * ToNumber(r, line);
                case "/":
                {
                    double rv = ToNumber(r, line);
                    if (rv == 0) throw new RuntimeError("Деление на ноль", line);
                    return ToNumber(l, line) / rv;
                }
                case "%":
                {
                    double rv = ToNumber(r, line);
                    if (rv == 0) throw new RuntimeError("Деление на ноль", line);
                    return ToNumber(l, line) % rv;
                }
                case "==": return AreEqual(l, r);
                case "!=": return !AreEqual(l, r);
                case "<":  return ToNumber(l, line) <  ToNumber(r, line);
                case ">":  return ToNumber(l, line) >  ToNumber(r, line);
                case "<=": return ToNumber(l, line) <= ToNumber(r, line);
                case ">=": return ToNumber(l, line) >= ToNumber(r, line);
                default: throw new RuntimeError($"Неизвестный оператор '{op}'", line);
            }
        }

        private static bool AreEqual(object a, object b)
        {
            if (a == null && b == null) return true;
            if (a == null || b == null) return false;
            if (a is double da && b is double db) return da == db;
            return a.Equals(b);
        }
    }

    /// <summary>
    /// Обёртка над встроенной функцией. Тело — корутина, потому что
    /// действия (move, turn, pickup) приостанавливают исполнение
    /// на время анимации.
    /// </summary>
    public sealed class BuiltinFunc
    {
        public delegate IEnumerator Impl(List<object> args, int line);
        private readonly Impl _impl;
        public BuiltinFunc(Impl impl) { _impl = impl; }
        public IEnumerator Invoke(List<object> args, int line) => _impl(args, line);
    }

    /// <summary>
    /// Пользовательская функция: ссылка на узел объявления + замыкание
    /// (то окружение, в котором функция была объявлена). Это даёт
    /// корректную семантику замыканий.
    /// </summary>
    public sealed class UserFunc
    {
        public readonly FunctionDecl Decl;
        public readonly Environment Closure;
        public UserFunc(FunctionDecl decl, Environment closure)
        {
            Decl = decl;
            Closure = closure;
        }
    }
}
