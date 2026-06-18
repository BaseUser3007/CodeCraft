using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CodeCraft.Core;

namespace CodeCraft.UI
{
    /// <summary>
    /// Связка всех элементов пользовательского интерфейса:
    /// редактор кода (TMP_InputField), номера строк, описание задачи,
    /// консоль вывода, кнопки Run/Stop/Reset, селектор уровня,
    /// модалка успеха, статистика и регулятор скорости.
    ///
    /// Этот MonoBehaviour — единая точка, через которую общаются
    /// GameManager и интерпретатор с UI.
    /// </summary>
    public sealed class GameUI : MonoBehaviour
    {
        [Header("Редактор и описание")]
        public TMP_InputField codeEditor;
        public TMP_Text lineNumbers;
        public TMP_Text taskTitle;
        public TMP_Text taskDescription;
        public TMP_Text taskHint;
        public TMP_Text lineHighlightOverlay;   // подсветка текущей строки (можно null)

        [Header("Управление")]
        public Button runButton;
        public Button stopButton;
        public Button resetButton;
        public TMP_Dropdown levelDropdown;
        public Slider speedSlider;              // от 0 (медленно) до 1 (быстро)

        [Header("Консоль и статистика")]
        public TMP_Text consoleText;
        public TMP_Text gemsCounter;
        public TMP_Text levelLabel;

        [Header("Модалка успеха")]
        public GameObject successPanel;
        public TMP_Text successStats;
        public Button successStayButton;
        public Button successNextButton;

        // --- внутреннее ---
        private GameManager _game;
        private StringBuilder _console = new StringBuilder();
        private int _highlightedLine = -1;

        /// <summary>Текущая задержка между шагами интерпретатора, в секундах.</summary>
        public float StepDelay
        {
            get
            {
                if (speedSlider == null) return 0.2f;
                // slider=0 → 0.6 сек, slider=1 → 0.05 сек
                return Mathf.Lerp(0.6f, 0.05f, speedSlider.value);
            }
        }

        public void Bind(GameManager game)
        {
            _game = game;
            if (runButton)   runButton.onClick.AddListener(OnRunClicked);
            if (stopButton)  stopButton.onClick.AddListener(OnStopClicked);
            if (resetButton) resetButton.onClick.AddListener(OnResetClicked);
            if (levelDropdown)
            {
                levelDropdown.ClearOptions();
                var options = new System.Collections.Generic.List<string>();
                for (int i = 0; i < LevelDatabase.Levels.Count; i++)
                    options.Add((i + 1) + ". " + LevelDatabase.Levels[i].Title.Replace("Урок ", ""));
                levelDropdown.AddOptions(options);
                levelDropdown.onValueChanged.AddListener(OnLevelChanged);
            }
            if (successStayButton) successStayButton.onClick.AddListener(() => successPanel.SetActive(false));
            if (successNextButton) successNextButton.onClick.AddListener(OnNextLevelClicked);
            if (codeEditor != null)
            {
                codeEditor.onValueChanged.AddListener(_ => UpdateLineNumbers());
            }
            if (successPanel != null) successPanel.SetActive(false);
        }

        // ===== Обработчики кнопок =====

        private void OnRunClicked()
        {
            ClearConsole();
            string code = codeEditor != null ? codeEditor.text : "";
            _game.RunCode(code);
        }

        private void OnStopClicked() => _game.StopCode();
        private void OnResetClicked() { _game.StopCode(); _game.ResetLevel(); ClearConsole(); }
        private void OnLevelChanged(int index) { _game.StopCode(); _game.LoadLevel(index); ClearConsole(); }
        private void OnNextLevelClicked() { successPanel.SetActive(false); _game.NextLevel(); ClearConsole(); }

        // ===== Вызовы со стороны GameManager / Interpreter =====

        public void OnLevelLoaded(LevelData level)
        {
            if (taskTitle)       taskTitle.text = level.Title;
            if (taskDescription) taskDescription.text = level.Description;
            if (taskHint)        taskHint.text = "✦ " + level.Hint;
            if (codeEditor != null)
            {
                codeEditor.text = level.StarterCode;
                UpdateLineNumbers();
            }
            if (levelDropdown != null && levelDropdown.value != _game.CurrentLevelIndex)
                levelDropdown.SetValueWithoutNotify(_game.CurrentLevelIndex);
            if (levelLabel) levelLabel.text = (_game.CurrentLevelIndex + 1).ToString();
            Log("Загружен свиток: " + level.Title);
            UpdateGemsCounter();
        }

        public void Log(string message)
        {
            if (consoleText == null) return;
            _console.AppendLine("› " + message);
            consoleText.text = _console.ToString();
        }

        public void ClearConsole()
        {
            _console.Clear();
            if (consoleText) consoleText.text = "";
        }

        public void HighlightLine(int line)
        {
            _highlightedLine = line;
            // Простая реализация: меняем lineNumbers, выделяя нужный номер цветом.
            UpdateLineNumbers();
            // Обновляем счётчик кристаллов после каждой инструкции — дёшево, заметно для игрока.
            UpdateGemsCounter();
        }

        public void SetRunningState(bool running)
        {
            if (runButton)   runButton.interactable = !running;
            if (stopButton)  stopButton.interactable = running;
            if (resetButton) resetButton.interactable = !running;
            if (levelDropdown) levelDropdown.interactable = !running;
            if (codeEditor)    codeEditor.interactable = !running;
        }

        public void ShowSuccess(int steps, int gems)
        {
            if (successPanel == null) return;
            successPanel.SetActive(true);
            int lines = (codeEditor != null) ? CountNonEmptyLines(codeEditor.text) : 0;
            if (successStats)
                successStats.text = $"шагов: {steps}    строк: {lines}    кристаллов: {gems}";
        }

        // ===== служебное =====

        private void UpdateGemsCounter()
        {
            if (gemsCounter == null || _game == null || _game.world == null) return;
            int total = _game.world.GemsCollected + _game.world.GemsRemaining;
            gemsCounter.text = $"{_game.world.GemsCollected}/{total}";
        }

        private void UpdateLineNumbers()
        {
            if (lineNumbers == null || codeEditor == null) return;
            int lineCount = 1;
            foreach (var c in codeEditor.text) if (c == '\n') lineCount++;
            var sb = new StringBuilder();
            for (int i = 1; i <= lineCount + 1; i++)
            {
                if (i == _highlightedLine)
                    sb.AppendLine($"<color=#F2C94C><b>{i}</b></color>");
                else
                    sb.AppendLine(i.ToString());
            }
            lineNumbers.text = sb.ToString();
        }

        private static int CountNonEmptyLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            int count = 0;
            foreach (var line in text.Split('\n'))
                if (!string.IsNullOrWhiteSpace(line)) count++;
            return count;
        }
    }
}
