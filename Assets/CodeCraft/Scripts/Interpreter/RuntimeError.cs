using System;

namespace CodeCraft.Interpreter
{
    /// <summary>
    /// Ошибка, возникающая на этапе разбора или исполнения кода игрока.
    /// Сообщения — на русском, чтобы выводить их прямо в консоль игры.
    /// </summary>
    public sealed class RuntimeError : Exception
    {
        public readonly int Line;

        public RuntimeError(string message, int line = -1) : base(message)
        {
            Line = line;
        }

        public override string ToString()
        {
            return Line >= 0 ? $"[Строка {Line}] {Message}" : Message;
        }
    }
}
