using System.Collections.Generic;

namespace CodeCraft.Interpreter
{
    // ============================================================
    // АБСТРАКТНОЕ СИНТАКСИЧЕСКОЕ ДЕРЕВО (AST)
    //
    // Парсер строит дерево из узлов этих классов. Интерпретатор
    // обходит дерево корутиной, выполняя действия и приостанавливаясь
    // на анимациях.
    //
    // Иерархия:
    //   AstNode (база)
    //     ├── ExprNode (выражения, возвращают значение)
    //     │     ├── LiteralExpr, IdentExpr
    //     │     ├── BinaryExpr, UnaryExpr
    //     │     ├── CallExpr, AssignExpr
    //     └── StmtNode (инструкции, ничего не возвращают)
    //           ├── ExprStmt, LetStmt, BlockStmt
    //           ├── IfStmt, WhileStmt, RepeatStmt, ForStmt
    //           ├── FunctionDecl, ReturnStmt
    // ============================================================

    public abstract class AstNode
    {
        public int Line;
    }

    public abstract class ExprNode : AstNode { }
    public abstract class StmtNode : AstNode { }

    // --- Выражения ---

    public sealed class LiteralExpr : ExprNode
    {
        public object Value;
    }

    public sealed class IdentExpr : ExprNode
    {
        public string Name;
    }

    public sealed class BinaryExpr : ExprNode
    {
        public string Op;          // "+", "-", "*", "/", "%", "==", "!=", "<", ">", "<=", ">=", "&&", "||"
        public ExprNode Left;
        public ExprNode Right;
    }

    public sealed class UnaryExpr : ExprNode
    {
        public string Op;          // "-", "!"
        public ExprNode Operand;
    }

    public sealed class CallExpr : ExprNode
    {
        public string Callee;      // имя вызываемой функции (упрощённо: callees — только идентификаторы)
        public List<ExprNode> Args = new List<ExprNode>();
    }

    public sealed class AssignExpr : ExprNode
    {
        public string Name;        // имя переменной
        public ExprNode Value;
    }

    // --- Инструкции ---

    public sealed class ExprStmt : StmtNode
    {
        public ExprNode Expression;
    }

    public sealed class LetStmt : StmtNode
    {
        public string Name;
        public ExprNode Initializer;   // может быть null
    }

    public sealed class BlockStmt : StmtNode
    {
        public List<StmtNode> Statements = new List<StmtNode>();
    }

    public sealed class IfStmt : StmtNode
    {
        public ExprNode Condition;
        public BlockStmt Then;
        public StmtNode Else;          // BlockStmt или ещё один IfStmt (else if) или null
    }

    public sealed class WhileStmt : StmtNode
    {
        public ExprNode Condition;
        public BlockStmt Body;
    }

    public sealed class RepeatStmt : StmtNode
    {
        public ExprNode Count;
        public BlockStmt Body;
    }

    public sealed class ForStmt : StmtNode
    {
        public StmtNode Init;          // LetStmt или ExprStmt с присваиванием, либо null
        public ExprNode Condition;     // может быть null (тогда true)
        public ExprNode Step;          // обычно AssignExpr, может быть null
        public BlockStmt Body;
    }

    public sealed class FunctionDecl : StmtNode
    {
        public string Name;
        public List<string> Parameters = new List<string>();
        public BlockStmt Body;
    }

    public sealed class ReturnStmt : StmtNode
    {
        public ExprNode Value;         // может быть null
    }
}
