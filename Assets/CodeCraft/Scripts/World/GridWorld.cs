using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using CodeCraft.Core;

namespace CodeCraft.World
{
    /// <summary>
    /// Мир уровня: сетка ячеек, стены, кристаллы и цель.
    /// Хранит игровое состояние и отвечает за визуализацию
    /// (создание UI-Image для каждой клетки, стены и кристалла).
    ///
    /// Координаты:
    ///   (col, row), где col растёт вправо, row растёт ВНИЗ.
    ///   В UI это превращается в:  x = col * cellSize,  y = -row * cellSize
    ///   (контейнер сетки якорится к верхнему-левому углу).
    /// </summary>
    public sealed class GridWorld : MonoBehaviour
    {
        [Header("Контейнер и размер")]
        [Tooltip("RectTransform, в который будут добавляться все клетки/стены/кристаллы")]
        public RectTransform gridContainer;
        [Tooltip("Размер ячейки в пикселях UI")]
        public float cellSize = 64f;

        [Header("UI-префабы (Image)")]
        public RectTransform cellPrefab;     // фон одной клетки
        public RectTransform wallPrefab;     // стена
        public RectTransform gemPrefab;      // кристалл
        public RectTransform goalPrefab;     // подсветка цели (опционально)

        // --- состояние ---
        public int Width  { get; private set; }
        public int Height { get; private set; }
        public Vector2Int Goal { get; private set; }

        private readonly HashSet<Vector2Int> _walls = new HashSet<Vector2Int>();
        private readonly HashSet<Vector2Int> _gems  = new HashSet<Vector2Int>();
        private int _initialGemCount;

        private readonly Dictionary<Vector2Int, RectTransform> _gemViews = new Dictionary<Vector2Int, RectTransform>();
        private readonly List<RectTransform> _spawned = new List<RectTransform>();

        public int GemsRemaining => _gems.Count;
        public int GemsCollected => _initialGemCount - _gems.Count;
        public bool AllGemsCollected => _gems.Count == 0;

        /// <summary>
        /// Загружает уровень в мир: чистит старое, ставит новое.
        /// </summary>
        public void LoadLevel(LevelData level)
        {
            ClearAll();

            Width  = level.Width;
            Height = level.Height;
            Goal   = level.Goal;

            // подгоняем размер контейнера под сетку
            if (gridContainer != null)
            {
                gridContainer.sizeDelta = new Vector2(Width * cellSize, Height * cellSize);
            }

            // фон-клетки
            for (int r = 0; r < Height; r++)
            for (int c = 0; c < Width; c++)
                SpawnAt(cellPrefab, new Vector2Int(c, r), 0);

            // стены
            foreach (var w in level.Walls)
            {
                _walls.Add(w);
                SpawnAt(wallPrefab, w, 1);
            }

            // цель
            if (goalPrefab != null)
                SpawnAt(goalPrefab, Goal, 1);

            // кристаллы
            foreach (var g in level.Gems)
            {
                _gems.Add(g);
                var view = SpawnAt(gemPrefab, g, 2);
                _gemViews[g] = view;
            }
            _initialGemCount = _gems.Count;
        }

        private RectTransform SpawnAt(RectTransform prefab, Vector2Int pos, int siblingOrder)
        {
            if (prefab == null || gridContainer == null) return null;
            var rt = Instantiate(prefab, gridContainer);
            rt.sizeDelta = new Vector2(cellSize, cellSize);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); // якоримся к верхнему-левому
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = GridToUi(pos);
            rt.gameObject.SetActive(true);
            _spawned.Add(rt);
            return rt;
        }

        public Vector2 GridToUi(Vector2Int pos)
        {
            return new Vector2(pos.x * cellSize, -pos.y * cellSize);
        }

        private void ClearAll()
        {
            foreach (var rt in _spawned)
                if (rt != null) Destroy(rt.gameObject);
            _spawned.Clear();
            _walls.Clear();
            _gems.Clear();
            _gemViews.Clear();
        }

        // ===== Запросы и действия =====

        public bool InBounds(Vector2Int p) => p.x >= 0 && p.x < Width && p.y >= 0 && p.y < Height;
        public bool IsWallAt(Vector2Int p) => _walls.Contains(p);

        public bool IsWallInFront(PlayerController player)
        {
            var next = player.Position + DirVector(player.Direction);
            return !InBounds(next) || IsWallAt(next);
        }

        public bool HasGemAt(Vector2Int p) => _gems.Contains(p);
        public bool IsGoalAt(Vector2Int p) => p == Goal;

        public bool TryPickup(Vector2Int p)
        {
            if (!_gems.Contains(p)) return false;
            _gems.Remove(p);
            if (_gemViews.TryGetValue(p, out var view) && view != null)
            {
                Destroy(view.gameObject);
                _gemViews.Remove(p);
            }
            return true;
        }

        public static Vector2Int DirVector(int dir)
        {
            switch (((dir % 4) + 4) % 4)
            {
                case 0: return new Vector2Int( 1,  0); // East
                case 1: return new Vector2Int( 0,  1); // South (вниз по экрану)
                case 2: return new Vector2Int(-1,  0); // West
                case 3: return new Vector2Int( 0, -1); // North (вверх)
                default: return Vector2Int.zero;
            }
        }
    }
}
