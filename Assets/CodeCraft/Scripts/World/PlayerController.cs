using System.Collections;
using UnityEngine;

namespace CodeCraft.World
{
    /// <summary>
    /// Контроллер «мага» — главного персонажа. Хранит текущую клетку
    /// и направление, умеет анимированно двигаться (move) и поворачивать.
    ///
    /// Анимация — корутиной, чтобы интерпретатор мог «ждать» её через yield.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class PlayerController : MonoBehaviour
    {
        [Tooltip("Ссылка на мир — для конверсии клеток в UI-координаты")]
        public GridWorld world;

        [Tooltip("Спрайт мага. Поворачивается вокруг центра при turnRight/turnLeft.")]
        public RectTransform spriteTransform;

        // 0 = вправо (восток), 1 = вниз, 2 = влево, 3 = вверх
        public int Direction { get; private set; }
        public Vector2Int Position { get; private set; }

        private RectTransform _rt;

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (spriteTransform == null) spriteTransform = _rt;
        }

        /// <summary>
        /// Мгновенно поставить персонажа в указанную клетку с указанным направлением.
        /// Используется при загрузке/сбросе уровня — без анимации.
        /// </summary>
        public void PlaceAt(Vector2Int pos, int dir)
        {
            Position = pos;
            Direction = ((dir % 4) + 4) % 4;
            if (_rt == null) _rt = GetComponent<RectTransform>();
            _rt.anchorMin = _rt.anchorMax = new Vector2(0, 1);
            _rt.pivot = new Vector2(0, 1);
            _rt.sizeDelta = new Vector2(world.cellSize, world.cellSize);
            _rt.anchoredPosition = world.GridToUi(pos);
            spriteTransform.localRotation = Quaternion.Euler(0, 0, DirToAngle(Direction));
        }

        /// <summary>
        /// Корутина: плавно переместить игрока на одну клетку вперёд за указанное время.
        /// Предполагается, что вызов прошёл проверку IsWallInFront (иначе игрок «врежется»).
        /// </summary>
        public IEnumerator AnimateMove(float duration)
        {
            var next = Position + GridWorld.DirVector(Direction);
            Position = next;
            Vector2 from = _rt.anchoredPosition;
            Vector2 to   = world.GridToUi(next);
            float t = 0f;
            duration = Mathf.Max(0.01f, duration);
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                // лёгкий ease-in-out
                k = k * k * (3f - 2f * k);
                _rt.anchoredPosition = Vector2.LerpUnclamped(from, to, k);
                yield return null;
            }
            _rt.anchoredPosition = to;
        }

        /// <summary>
        /// Корутина: плавный поворот персонажа. delta = +1 (turnRight), -1 (turnLeft).
        /// </summary>
        public IEnumerator AnimateTurn(int delta, float duration)
        {
            int newDir = ((Direction + delta) % 4 + 4) % 4;
            float fromAngle = spriteTransform.localEulerAngles.z;
            float toAngle = DirToAngle(newDir);
            // приводим toAngle к ближайшему по кратчайшему пути
            float diff = Mathf.DeltaAngle(fromAngle, toAngle);
            float t = 0f;
            duration = Mathf.Max(0.01f, duration);
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / duration);
                k = k * k * (3f - 2f * k);
                spriteTransform.localRotation = Quaternion.Euler(0, 0, fromAngle + diff * k);
                yield return null;
            }
            Direction = newDir;
            spriteTransform.localRotation = Quaternion.Euler(0, 0, toAngle);
        }

        /// <summary>
        /// Преобразование «направление → угол поворота спрайта вокруг Z».
        /// Предполагается, что исходный спрайт смотрит ВПРАВО.
        /// </summary>
        private static float DirToAngle(int dir)
        {
            switch (((dir % 4) + 4) % 4)
            {
                case 0: return 0f;     // вправо
                case 1: return -90f;   // вниз
                case 2: return 180f;   // влево
                case 3: return 90f;    // вверх
                default: return 0f;
            }
        }
    }
}
