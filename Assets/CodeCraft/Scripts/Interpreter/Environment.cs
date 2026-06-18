using System.Collections.Generic;

namespace CodeCraft.Interpreter
{
    /// <summary>
    /// Лексическое окружение (scope). Хранит переменные и функции,
    /// которые видны в текущем блоке. Цепочка через _parent
    /// реализует вложенные области видимости и замыкания.
    /// </summary>
    public sealed class Environment
    {
        private readonly Dictionary<string, object> _values = new Dictionary<string, object>();
        private readonly Environment _parent;

        public Environment(Environment parent = null) { _parent = parent; }

        public void Define(string name, object value)
        {
            _values[name] = value;
        }

        public object Get(string name, int line)
        {
            if (_values.TryGetValue(name, out var v)) return v;
            if (_parent != null) return _parent.Get(name, line);
            throw new RuntimeError($"Не определено: '{name}'", line);
        }

        /// <summary>
        /// Пытается найти переменную в текущей или родительской области
        /// и присвоить ей значение. Если переменная нигде не объявлена —
        /// объявляет её в текущей области (мягкое поведение).
        /// </summary>
        public void Assign(string name, object value)
        {
            if (_values.ContainsKey(name)) { _values[name] = value; return; }
            if (_parent != null && _parent.Has(name)) { _parent.Assign(name, value); return; }
            _values[name] = value;
        }

        public bool Has(string name)
        {
            if (_values.ContainsKey(name)) return true;
            return _parent != null && _parent.Has(name);
        }
    }
}
