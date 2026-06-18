using System.Collections.Generic;

namespace CodeCraft.Interpreter
{
    /// <summary>
    /// Парсер рекурсивного спуска. Строит AST из плоского потока токенов.
    ///
    /// Грамматика (упрощённо):
    ///   program     := statement*
    ///   statement   := letStmt | ifStmt | whileStmt | repeatStmt | forStmt
    ///                | functionDecl | returnStmt | block | exprStmt
    ///   exprStmt    := expression ';'?
    ///   expression  := assignment
    ///   assignment  := IDENT '=' assignment | logicOr
    ///   logicOr     := logicAnd ('||' logicAnd)*
    ///   logicAnd    := equality ('&&' equality)*
    ///   equality    := relational (('=='|'!=') relational)*
    ///   relational  := additive (('&lt;'|'&gt;'|'&lt;='|'&gt;=') additive)*
    ///   additive    := multiplicative (('+'|'-') multiplicative)*
    ///   multiplicative := unary (('*'|'/'|'%') unary)*
    ///   unary       := ('!'|'-') unary | call
    ///   call        := primary ('(' args? ')')?
    ///   primary     := NUMBER | STRING | TRUE | FALSE | NULL | IDENT | '(' expression ')'
    /// </summary>
    public sealed class Parser
    {
        private readonly List<Token> _tokens;
        private int _current = 0;

        public Parser(List<Token> tokens) { _tokens = tokens; }

        public BlockStmt Parse()
        {
            var root = new BlockStmt { Line = 1 };
            while (!IsAtEnd())
                root.Statements.Add(ParseStatement());
            return root;
        }

        // --- инструкции ---

        private StmtNode ParseStatement()
        {
            if (Match(TokenType.Let)) return ParseLet();
            if (Match(TokenType.If)) return ParseIf();
            if (Match(TokenType.While)) return ParseWhile();
            if (Match(TokenType.Repeat)) return ParseRepeat();
            if (Match(TokenType.For)) return ParseFor();
            if (Match(TokenType.Function)) return ParseFunctionDecl();
            if (Match(TokenType.Return)) return ParseReturn();
            if (Check(TokenType.LBrace)) return ParseBlock();
            return ParseExprStatement();
        }

        private LetStmt ParseLet()
        {
            int line = Previous().Line;
            var name = Consume(TokenType.Identifier, "Ожидалось имя переменной после 'let'").Lexeme;
            ExprNode init = null;
            if (Match(TokenType.Assign))
                init = ParseExpression();
            Match(TokenType.Semicolon); // ';' необязательна
            return new LetStmt { Name = name, Initializer = init, Line = line };
        }

        private IfStmt ParseIf()
        {
            int line = Previous().Line;
            Consume(TokenType.LParen, "Ожидалась '(' после 'if'");
            var cond = ParseExpression();
            Consume(TokenType.RParen, "Ожидалась ')' после условия");
            var thenBlock = ParseBlock();
            StmtNode elseBranch = null;
            if (Match(TokenType.Else))
            {
                if (Match(TokenType.If))
                    elseBranch = ParseIf();           // else if
                else
                    elseBranch = ParseBlock();
            }
            return new IfStmt { Condition = cond, Then = thenBlock, Else = elseBranch, Line = line };
        }

        private WhileStmt ParseWhile()
        {
            int line = Previous().Line;
            Consume(TokenType.LParen, "Ожидалась '(' после 'while'");
            var cond = ParseExpression();
            Consume(TokenType.RParen, "Ожидалась ')' после условия");
            var body = ParseBlock();
            return new WhileStmt { Condition = cond, Body = body, Line = line };
        }

        private RepeatStmt ParseRepeat()
        {
            int line = Previous().Line;
            Consume(TokenType.LParen, "Ожидалась '(' после 'repeat'");
            var count = ParseExpression();
            Consume(TokenType.RParen, "Ожидалась ')' после количества повторов");
            var body = ParseBlock();
            return new RepeatStmt { Count = count, Body = body, Line = line };
        }

        private ForStmt ParseFor()
        {
            int line = Previous().Line;
            Consume(TokenType.LParen, "Ожидалась '(' после 'for'");

            StmtNode init = null;
            if (Match(TokenType.Semicolon)) { init = null; }
            else if (Match(TokenType.Let)) { init = ParseLet(); }
            else
            {
                var expr = ParseExpression();
                Match(TokenType.Semicolon);
                init = new ExprStmt { Expression = expr, Line = line };
            }

            ExprNode cond = null;
            if (!Check(TokenType.Semicolon))
                cond = ParseExpression();
            Consume(TokenType.Semicolon, "Ожидалась ';' в for-цикле");

            ExprNode step = null;
            if (!Check(TokenType.RParen))
                step = ParseExpression();
            Consume(TokenType.RParen, "Ожидалась ')' после for-цикла");

            var body = ParseBlock();
            return new ForStmt { Init = init, Condition = cond, Step = step, Body = body, Line = line };
        }

        private FunctionDecl ParseFunctionDecl()
        {
            int line = Previous().Line;
            var name = Consume(TokenType.Identifier, "Ожидалось имя функции").Lexeme;
            Consume(TokenType.LParen, "Ожидалась '(' после имени функции");
            var parameters = new List<string>();
            if (!Check(TokenType.RParen))
            {
                do
                {
                    var p = Consume(TokenType.Identifier, "Ожидалось имя параметра").Lexeme;
                    parameters.Add(p);
                } while (Match(TokenType.Comma));
            }
            Consume(TokenType.RParen, "Ожидалась ')' после параметров");
            var body = ParseBlock();
            return new FunctionDecl { Name = name, Parameters = parameters, Body = body, Line = line };
        }

        private ReturnStmt ParseReturn()
        {
            int line = Previous().Line;
            ExprNode value = null;
            if (!Check(TokenType.Semicolon) && !Check(TokenType.RBrace))
                value = ParseExpression();
            Match(TokenType.Semicolon);
            return new ReturnStmt { Value = value, Line = line };
        }

        private BlockStmt ParseBlock()
        {
            int line = Peek().Line;
            Consume(TokenType.LBrace, "Ожидалась '{'");
            var block = new BlockStmt { Line = line };
            while (!Check(TokenType.RBrace) && !IsAtEnd())
                block.Statements.Add(ParseStatement());
            Consume(TokenType.RBrace, "Ожидалась '}'");
            return block;
        }

        private ExprStmt ParseExprStatement()
        {
            int line = Peek().Line;
            var expr = ParseExpression();
            Match(TokenType.Semicolon);
            return new ExprStmt { Expression = expr, Line = line };
        }

        // --- выражения ---

        private ExprNode ParseExpression() => ParseAssignment();

        private ExprNode ParseAssignment()
        {
            var expr = ParseOr();
            if (Match(TokenType.Assign))
            {
                int line = Previous().Line;
                var value = ParseAssignment();
                if (expr is IdentExpr id)
                    return new AssignExpr { Name = id.Name, Value = value, Line = line };
                throw new RuntimeError("Слева от '=' должно быть имя переменной", line);
            }
            return expr;
        }

        private ExprNode ParseOr()
        {
            var left = ParseAnd();
            while (Match(TokenType.Or))
            {
                int line = Previous().Line;
                var right = ParseAnd();
                left = new BinaryExpr { Op = "||", Left = left, Right = right, Line = line };
            }
            return left;
        }

        private ExprNode ParseAnd()
        {
            var left = ParseEquality();
            while (Match(TokenType.And))
            {
                int line = Previous().Line;
                var right = ParseEquality();
                left = new BinaryExpr { Op = "&&", Left = left, Right = right, Line = line };
            }
            return left;
        }

        private ExprNode ParseEquality()
        {
            var left = ParseRelational();
            while (Match(TokenType.Eq, TokenType.NotEq))
            {
                string op = Previous().Lexeme;
                int line = Previous().Line;
                var right = ParseRelational();
                left = new BinaryExpr { Op = op, Left = left, Right = right, Line = line };
            }
            return left;
        }

        private ExprNode ParseRelational()
        {
            var left = ParseAdditive();
            while (Match(TokenType.Lt, TokenType.Gt, TokenType.LtEq, TokenType.GtEq))
            {
                string op = Previous().Lexeme;
                int line = Previous().Line;
                var right = ParseAdditive();
                left = new BinaryExpr { Op = op, Left = left, Right = right, Line = line };
            }
            return left;
        }

        private ExprNode ParseAdditive()
        {
            var left = ParseMultiplicative();
            while (Match(TokenType.Plus, TokenType.Minus))
            {
                string op = Previous().Lexeme;
                int line = Previous().Line;
                var right = ParseMultiplicative();
                left = new BinaryExpr { Op = op, Left = left, Right = right, Line = line };
            }
            return left;
        }

        private ExprNode ParseMultiplicative()
        {
            var left = ParseUnary();
            while (Match(TokenType.Star, TokenType.Slash, TokenType.Percent))
            {
                string op = Previous().Lexeme;
                int line = Previous().Line;
                var right = ParseUnary();
                left = new BinaryExpr { Op = op, Left = left, Right = right, Line = line };
            }
            return left;
        }

        private ExprNode ParseUnary()
        {
            if (Match(TokenType.Not, TokenType.Minus))
            {
                string op = Previous().Lexeme;
                int line = Previous().Line;
                var operand = ParseUnary();
                return new UnaryExpr { Op = op, Operand = operand, Line = line };
            }
            return ParseCall();
        }

        private ExprNode ParseCall()
        {
            var primary = ParsePrimary();
            if (primary is IdentExpr id && Match(TokenType.LParen))
            {
                int line = Previous().Line;
                var call = new CallExpr { Callee = id.Name, Line = line };
                if (!Check(TokenType.RParen))
                {
                    do { call.Args.Add(ParseExpression()); }
                    while (Match(TokenType.Comma));
                }
                Consume(TokenType.RParen, "Ожидалась ')' после аргументов");
                return call;
            }
            return primary;
        }

        private ExprNode ParsePrimary()
        {
            int line = Peek().Line;
            if (Match(TokenType.Number, TokenType.String))
                return new LiteralExpr { Value = Previous().Literal, Line = line };
            if (Match(TokenType.True))   return new LiteralExpr { Value = true, Line = line };
            if (Match(TokenType.False))  return new LiteralExpr { Value = false, Line = line };
            if (Match(TokenType.Null))   return new LiteralExpr { Value = null, Line = line };
            if (Match(TokenType.Identifier))
                return new IdentExpr { Name = Previous().Lexeme, Line = line };
            if (Match(TokenType.LParen))
            {
                var expr = ParseExpression();
                Consume(TokenType.RParen, "Ожидалась ')' после выражения");
                return expr;
            }
            throw new RuntimeError($"Неожиданный токен '{Peek().Lexeme}'", line);
        }

        // --- утилиты ---

        private bool IsAtEnd() => Peek().Type == TokenType.Eof;
        private Token Peek() => _tokens[_current];
        private Token Previous() => _tokens[_current - 1];

        private bool Check(TokenType type)
        {
            if (IsAtEnd()) return type == TokenType.Eof;
            return Peek().Type == type;
        }

        private bool Match(params TokenType[] types)
        {
            foreach (var t in types)
            {
                if (Check(t)) { _current++; return true; }
            }
            return false;
        }

        private Token Consume(TokenType type, string message)
        {
            if (Check(type)) { _current++; return Previous(); }
            throw new RuntimeError(message, Peek().Line);
        }
    }
}
