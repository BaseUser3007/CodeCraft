using System.Collections.Generic;
using UnityEngine;

namespace CodeCraft.Core
{
    /// <summary>
    /// Декларативное описание одного уровня. Хранится как обычный C#-объект
    /// в LevelDatabase. (Вариант с ScriptableObject тоже возможен,
    /// но требует ручной правки .asset-файлов в редакторе — для учебного
    /// проекта код-первый подход проще.)
    /// </summary>
    public sealed class LevelData
    {
        public string Title;
        public string Description;
        public string Hint;
        public string StarterCode;
        public string SuccessHint;

        public int Width;
        public int Height;
        public Vector2Int PlayerStart;
        public int PlayerDirection;       // 0=восток, 1=юг, 2=запад, 3=север
        public Vector2Int Goal;

        public List<Vector2Int> Walls = new List<Vector2Int>();
        public List<Vector2Int> Gems  = new List<Vector2Int>();
    }
}
