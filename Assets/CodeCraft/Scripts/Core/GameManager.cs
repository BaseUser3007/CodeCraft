using System.Collections;
using UnityEngine;
using CodeCraft.Interpreter;
using CodeCraft.World;
using CodeCraft.UI;

namespace CodeCraft.Core
{
    /// <summary>
    /// Главный «дирижёр» сцены. Связывает мир, игрока, UI и интерпретатор.
    /// Хранит ссылку на текущий уровень, запускает/останавливает выполнение кода.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        [Header("Ссылки на сцены")]
        public GridWorld world;
        public PlayerController player;
        public GameUI ui;

        public int CurrentLevelIndex { get; private set; }
        public LevelData CurrentLevel => LevelDatabase.Levels[CurrentLevelIndex];

        private Interpreter.Interpreter _interpreter;
        private Coroutine _runCoroutine;
        private bool _isRunning;

        private void Start()
        {
            if (ui == null || world == null || player == null)
            {
                Debug.LogError("[CodeCraft] Не назначены ссылки на GameManager — проверь Inspector.");
                return;
            }
            ui.Bind(this);
            LoadLevel(0);
        }

        public void LoadLevel(int index)
        {
            if (index < 0 || index >= LevelDatabase.Levels.Count) return;
            CurrentLevelIndex = index;
            var lvl = CurrentLevel;
            world.LoadLevel(lvl);
            player.PlaceAt(lvl.PlayerStart, lvl.PlayerDirection);
            player.transform.SetAsLastSibling();
            ui.OnLevelLoaded(lvl);
        }

        public void ResetLevel() => LoadLevel(CurrentLevelIndex);

        public void NextLevel()
        {
            int next = CurrentLevelIndex + 1;
            if (next < LevelDatabase.Levels.Count) LoadLevel(next);
            else ui.Log("[Игра пройдена!] Это был последний уровень.");
        }

        public void RunCode(string source)
        {
            if (_isRunning) return;
            // Сброс ТОЛЬКО мира и игрока — БЕЗ перезагрузки текста редактора,
            // иначе код игрока стирался бы при каждом запуске.
            var lvl = CurrentLevel;
            world.LoadLevel(lvl);
            player.PlaceAt(lvl.PlayerStart, lvl.PlayerDirection);
            player.transform.SetAsLastSibling();

            try
            {
                var tokens = new Tokenizer(source).Tokenize();
                var ast = new Parser(tokens).Parse();
                _interpreter = new Interpreter.Interpreter(
                    player, world,
                    ui.Log,
                    ui.HighlightLine,
                    () => ui.StepDelay
                );
                _isRunning = true;
                ui.SetRunningState(true);
                _runCoroutine = StartCoroutine(RunRoutine(ast));
            }
            catch (RuntimeError re)
            {
                ui.Log("[Ошибка разбора] " + re.ToString());
            }
            catch (System.Exception e)
            {
                ui.Log("[Неожиданная ошибка] " + e.Message);
            }
        }

        private IEnumerator RunRoutine(BlockStmt ast)
        {
            yield return _interpreter.Run(ast, OnRunComplete);
        }

        private void OnRunComplete()
        {
            _isRunning = false;
            ui.SetRunningState(false);
            ui.HighlightLine(-1);

            // Условие победы: все кристаллы собраны И игрок на цели.
            bool won = world.AllGemsCollected && world.IsGoalAt(player.Position);
            if (won && !_interpreter.Aborted)
            {
                ui.ShowSuccess(_interpreter.Steps, world.GemsCollected);
            }
            else if (!_interpreter.Aborted)
            {
                if (!world.AllGemsCollected)
                    ui.Log("Цель не достигнута: остались несобранные кристаллы.");
                else if (!world.IsGoalAt(player.Position))
                    ui.Log("Цель не достигнута: маг не на финишной клетке.");
            }
        }

        public void StopCode()
        {
            if (_interpreter != null) _interpreter.Abort();
            if (_runCoroutine != null) { StopCoroutine(_runCoroutine); _runCoroutine = null; }
            _isRunning = false;
            ui.SetRunningState(false);
            ui.HighlightLine(-1);
        }

        public bool IsRunning => _isRunning;
    }
}
