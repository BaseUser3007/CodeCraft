using System.Collections.Generic;
using System.Text;

namespace CodeCraft.Interpreter
{
    /// <summary>
    /// Лексический анализатор. Превращает исходный текст программы игрока
    /// в плоский список токенов для парсера.
    /// Поддерживает: ключевые слова, идентификаторы, числовые и строковые
    /// литералы, операторы, однострочные (// ...) и многострочные (/* ... */)
    /// комментарии.
    /// </summary>
    public sealed class Tokenizer
    {
        private readonly string _source;
        private readonly List<Token> _tokens = new List<Token>();
        private int _start = 0;
        private int _current = 0;
        private int _line = 1;

        private static readonly Dictionary<string, TokenType> Keywords = new Dictionary<string, TokenType>
        {
            { "let",      TokenType.Let },
            { "if",       TokenType.If },
            { "else",     TokenType.Else },
            { "while",    TokenType.While },
            { "repeat",   TokenType.Repeat },
            { "for",      TokenType.For },
            { "function", TokenType.Function },
            { "return",   TokenType.Return },
            { "true",     TokenType.True },
            { "false",    TokenType.False },
            { "null",     TokenType.Null },
        };

        public Tokenizer(string source)
        {
            _source = source ?? "";
        }

        public List<Token> Tokenize()
        {
            while (!IsAtEnd())
            {
                _start = _current;
                ScanToken();
            }
            _tokens.Add(new Token(TokenType.Eof, "", null, _line));
            return _tokens;
        }

        private void ScanToken()
        {
            char c = Advance();
            switch (c)
            {
                case '(': AddToken(TokenType.LParen); break;
                case ')': AddToken(TokenType.RParen); break;
                case '{': AddToken(TokenType.LBrace); break;
                case '}': AddToken(TokenType.RBrace); break;
                case ',': AddToken(TokenType.Comma); break;
                case ';': AddToken(TokenType.Semicolon); break;
                case '+': AddToken(TokenType.Plus); break;
                case '-': AddToken(TokenType.Minus); break;
                case '*': AddToken(TokenType.Star); break;
                case '%': AddToken(TokenType.Percent); break;
                case '/':
                    if (Match('/'))
                    {
                        // однострочный комментарий до конца строки
                        while (!IsAtEnd() && Peek() != '\n') Advance();
                    }
                    else if (Match('*'))
                    {
                        // многострочный комментарий
                        while (!IsAtEnd() && !(Peek() == '*' && PeekNext() == '/'))
                        {
                            if (Peek() == '\n') _line++;
                            Advance();
                        }
                        if (!IsAtEnd()) { Advance(); Advance(); } // съесть */
                    }
                    else AddToken(TokenType.Slash);
                    break;
                case '=':
                    AddToken(Match('=') ? TokenType.Eq : TokenType.Assign);
                    break;
                case '!':
                    AddToken(Match('=') ? TokenType.NotEq : TokenType.Not);
                    break;
                case '<':
                    AddToken(Match('=') ? TokenType.LtEq : TokenType.Lt);
                    break;
                case '>':
                    AddToken(Match('=') ? TokenType.GtEq : TokenType.Gt);
                    break;
                case '&':
                    if (Match('&')) AddToken(TokenType.And);
                    else throw new RuntimeError("Ожидался '&&'", _line);
                    break;
                case '|':
                    if (Match('|')) AddToken(TokenType.Or);
                    else throw new RuntimeError("Ожидался '||'", _line);
                    break;
                case ' ':
                case '\r':
                case '\t':
                    break; // пропускаем пробельные символы
                case '\n':
                    _line++;
                    break;
                case '"':
                    ScanString();
                    break;
                default:
                    if (IsDigit(c)) ScanNumber();
                    else if (IsAlpha(c)) ScanIdentifier();
                    else throw new RuntimeError($"Неожиданный символ '{c}'", _line);
                    break;
            }
        }

        private void ScanString()
        {
            var sb = new StringBuilder();
            while (!IsAtEnd() && Peek() != '"')
            {
                char ch = Peek();
                if (ch == '\n') _line++;
                if (ch == '\\' && _current + 1 < _source.Length)
                {
                    // простые экранирования
                    char next = _source[_current + 1];
                    switch (next)
                    {
                        case 'n': sb.Append('\n'); break;
                        case 't': sb.Append('\t'); break;
                        case '"': sb.Append('"'); break;
                        case '\\': sb.Append('\\'); break;
                        default: sb.Append(next); break;
                    }
                    _current += 2;
                    continue;
                }
                sb.Append(ch);
                Advance();
            }
            if (IsAtEnd()) throw new RuntimeError("Незакрытая строка", _line);
            Advance(); // съесть закрывающую кавычку
            _tokens.Add(new Token(TokenType.String, _source.Substring(_start, _current - _start), sb.ToString(), _line));
        }

        private void ScanNumber()
        {
            while (!IsAtEnd() && IsDigit(Peek())) Advance();
            if (!IsAtEnd() && Peek() == '.' && IsDigit(PeekNext()))
            {
                Advance();
                while (!IsAtEnd() && IsDigit(Peek())) Advance();
            }
            string lexeme = _source.Substring(_start, _current - _start);
            double value = double.Parse(lexeme, System.Globalization.CultureInfo.InvariantCulture);
            _tokens.Add(new Token(TokenType.Number, lexeme, value, _line));
        }

        private void ScanIdentifier()
        {
            while (!IsAtEnd() && IsAlphaNumeric(Peek())) Advance();
            string text = _source.Substring(_start, _current - _start);
            TokenType type = Keywords.TryGetValue(text, out var kw) ? kw : TokenType.Identifier;
            object literal = null;
            if (type == TokenType.True) literal = true;
            else if (type == TokenType.False) literal = false;
            _tokens.Add(new Token(type, text, literal, _line));
        }

        // --- утилиты ---

        private bool IsAtEnd() => _current >= _source.Length;
        private char Advance() => _source[_current++];
        private char Peek() => IsAtEnd() ? '\0' : _source[_current];
        private char PeekNext() => _current + 1 >= _source.Length ? '\0' : _source[_current + 1];

        private bool Match(char expected)
        {
            if (IsAtEnd() || _source[_current] != expected) return false;
            _current++;
            return true;
        }

        private void AddToken(TokenType type)
        {
            string lexeme = _source.Substring(_start, _current - _start);
            _tokens.Add(new Token(type, lexeme, null, _line));
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';
        private static bool IsAlpha(char c) => (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || c == '_';
        private static bool IsAlphaNumeric(char c) => IsAlpha(c) || IsDigit(c);
    }
}
