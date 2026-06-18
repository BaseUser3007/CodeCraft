namespace CodeCraft.Interpreter
{
    /// <summary>
    /// Тип лексической единицы. Используется и парсером, и токенайзером.
    /// </summary>
    public enum TokenType
    {
        // Литералы
        Number, String, True, False, Null,
        // Идентификатор
        Identifier,
        // Ключевые слова
        Let, If, Else, While, Repeat, For, Function, Return,
        // Пунктуация
        LParen, RParen, LBrace, RBrace, Comma, Semicolon,
        // Операторы
        Assign,         // =
        Eq, NotEq,      // == !=
        Lt, Gt, LtEq, GtEq,
        Plus, Minus, Star, Slash, Percent,
        And, Or, Not,
        // Конец потока
        Eof
    }

    /// <summary>
    /// Атомарный токен, выдаваемый токенайзером.
    /// Хранит исходный текст лексемы, литеральное значение (для чисел/строк)
    /// и номер строки — для диагностики ошибок.
    /// </summary>
    public sealed class Token
    {
        public readonly TokenType Type;
        public readonly string Lexeme;
        public readonly object Literal;
        public readonly int Line;

        public Token(TokenType type, string lexeme, object literal, int line)
        {
            Type = type;
            Lexeme = lexeme;
            Literal = literal;
            Line = line;
        }

        public override string ToString() => $"{Type}({Lexeme}) @ line {Line}";
    }
}
