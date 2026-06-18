using System.Collections.Generic;
using UnityEngine;

namespace CodeCraft.Core
{
    /// <summary>
    /// Все 7 уровней игры, объявленные в коде. Идёт от простого
    /// (один move) к сложному (функции и алгоритм обхода).
    /// </summary>
    public static class LevelDatabase
    {
        public static readonly List<LevelData> Levels = new List<LevelData>
        {
            // ============================================================
            // 1. ПЕРВЫЙ ШАГ
            // ============================================================
            new LevelData
            {
                Title = "Урок I: Первый Шаг",
                Description = "Маг должен дойти до кристалла и поднять его. " +
                              "move() — шаг вперёд. pickup() — собрать кристалл с текущей клетки.",
                Hint = "Между героем и кристаллом 3 клетки. Не забудь pickup() в конце.",
                StarterCode =
@"// Сделай 3 шага и подбери кристалл
move()
move()
move()
pickup()
",
                Width = 8, Height = 5,
                PlayerStart = new Vector2Int(1, 2),
                PlayerDirection = 0,
                Goal = new Vector2Int(4, 2),
                Gems = new List<Vector2Int> { new Vector2Int(4, 2) },
            },

            // ============================================================
            // 2. СИЛА ЦИКЛА
            // ============================================================
            new LevelData
            {
                Title = "Урок II: Сила Цикла",
                Description = "Длинный коридор. Писать семь раз move() — скучно. " +
                              "Используй repeat(n) { ... } — повторение n раз.",
                Hint = "repeat(7) { move() } — повторяет шаг семь раз. Затем pickup().",
                StarterCode =
@"// Повтори move() нужное число раз
repeat(7) {
    move()
}
pickup()
",
                Width = 10, Height = 5,
                PlayerStart = new Vector2Int(1, 2),
                PlayerDirection = 0,
                Goal = new Vector2Int(8, 2),
                Gems = new List<Vector2Int> { new Vector2Int(8, 2) },
            },

            // ============================================================
            // 3. ПОВОРОТ
            // ============================================================
            new LevelData
            {
                Title = "Урок III: Поворот",
                Description = "Кристалл за углом. Нужны turnRight() и turnLeft() — " +
                              "поворот персонажа вправо или влево на 90°.",
                Hint = "4 шага вправо → turnRight() → 3 шага вниз → pickup().",
                StarterCode =
@"// Прямо до угла, затем направо вниз
repeat(4) { move() }
turnRight()
repeat(3) { move() }
pickup()
",
                Width = 8, Height = 6,
                PlayerStart = new Vector2Int(1, 1),
                PlayerDirection = 0,
                Goal = new Vector2Int(5, 4),
                Gems = new List<Vector2Int> { new Vector2Int(5, 4) },
            },

            // ============================================================
            // 4. ЛАБИРИНТ
            // ============================================================
            new LevelData
            {
                Title = "Урок IV: Лабиринт",
                Description = "Стены преграждают путь. Нужно их обойти, используя " +
                              "комбинацию move() и поворотов. Подсказка: isWall() возвращает true, " +
                              "если впереди стена.",
                Hint = "В этом мире стены образуют коридор. Иди вокруг них через нижний и верхний обходные пути.",
                StarterCode =
@"// Маршрут вокруг стен
move()              // (2,1)
turnRight()         // вниз
repeat(4) { move() } // (2,5)
turnLeft()          // вправо
repeat(2) { move() } // (4,5)
turnLeft()          // вверх
repeat(5) { move() } // (4,0)
turnRight()         // вправо
repeat(3) { move() } // (7,0)
turnRight()         // вниз
repeat(4) { move() } // (7,4)
pickup()
",
                Width = 9, Height = 6,
                PlayerStart = new Vector2Int(1, 1),
                PlayerDirection = 0,
                Goal = new Vector2Int(7, 4),
                Gems = new List<Vector2Int> { new Vector2Int(7, 4) },
                Walls = new List<Vector2Int>
                {
                    new Vector2Int(3, 1),
                    new Vector2Int(3, 2),
                    new Vector2Int(5, 3),
                    new Vector2Int(5, 4),
                    new Vector2Int(5, 5),
                },
            },

            // ============================================================
            // 5. НЕСКОЛЬКО ЦЕЛЕЙ
            // ============================================================
            new LevelData
            {
                Title = "Урок V: Несколько Целей",
                Description = "На пути несколько кристаллов. Используй while(!isWall()) " +
                              "чтобы идти, пока стена не помешает, и проверяй isGem() — " +
                              "не пропусти ни одного.",
                Hint = "Один цикл while — и условный pickup() внутри.",
                StarterCode =
@"// Иди до стены, собирая всё на пути
while (!isWall()) {
    if (isGem()) {
        pickup()
    }
    move()
}
// последняя клетка перед стеной — тоже проверь
if (isGem()) { pickup() }
",
                Width = 8, Height = 6,
                PlayerStart = new Vector2Int(0, 3),
                PlayerDirection = 0,
                Goal = new Vector2Int(7, 3),
                Gems = new List<Vector2Int>
                {
                    new Vector2Int(1, 3),
                    new Vector2Int(3, 3),
                    new Vector2Int(5, 3),
                    new Vector2Int(7, 3),
                },
            },

            // ============================================================
            // 6. МАГИЯ ФУНКЦИЙ
            // ============================================================
            new LevelData
            {
                Title = "Урок VI: Магия Функций",
                Description = "Объяви свою функцию через function name() { ... } — это " +
                              "позволит давать имена сложным действиям. Здесь нужна функция " +
                              "step(): шаг + проверка + сбор.",
                Hint = "function step() { move(); if (isGem()) pickup(); } — и затем повтори семь раз.",
                StarterCode =
@"// Функция — обычный шаг с проверкой
function step() {
    move()
    if (isGem()) {
        pickup()
    }
}

repeat(7) { step() }
",
                Width = 9, Height = 6,
                PlayerStart = new Vector2Int(0, 3),
                PlayerDirection = 0,
                Goal = new Vector2Int(7, 3),
                Gems = new List<Vector2Int>
                {
                    new Vector2Int(2, 3),
                    new Vector2Int(4, 3),
                    new Vector2Int(5, 3),
                    new Vector2Int(7, 3),
                },
            },

            // ============================================================
            // 7. АЛГОРИТМ ОБХОДА
            // ============================================================
            new LevelData
            {
                Title = "Урок VII: Алгоритм Обхода",
                Description = "Свободный мир, кристаллы по углам. Соверши обход и собери " +
                              "все три. Объяви функции для длинной и короткой стороны.",
                Hint = "Каждая функция: пройти N клеток → pickup → повернуть направо.",
                StarterCode =
@"// Две функции — две стороны прямоугольника
function longSide() {
    repeat(6) { move() }
    pickup()
    turnRight()
}
function shortSide() {
    repeat(3) { move() }
    pickup()
    turnRight()
}

longSide()    // вправо до угла
shortSide()   // вниз
longSide()    // влево до конца
",
                Width = 9, Height = 6,
                PlayerStart = new Vector2Int(1, 1),
                PlayerDirection = 0,
                Goal = new Vector2Int(1, 4),
                Gems = new List<Vector2Int>
                {
                    new Vector2Int(7, 1),
                    new Vector2Int(7, 4),
                    new Vector2Int(1, 4),
                },
            },
        };
    }
}
