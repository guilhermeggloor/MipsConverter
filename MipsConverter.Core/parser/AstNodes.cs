namespace MipsConverter.Core.Parser;

public abstract record Statement;
public record VarDecl(string Name, Expression Value) : Statement;
public record Assignment(string Name, Expression Value) : Statement;
public record IfStmt(BinaryExpr Condition, List<Statement> ThenBody, List<Statement>? ElseBody) : Statement;
public record WhileStmt(BinaryExpr Condition, List<Statement> Body) : Statement;
public record ArrayDecl(string Name, int Size, List<int>? InitialValues) : Statement;
public record ArrayAssignment(string Name, Expression Index, Expression Value) : Statement;
public record ArrayAccessExpr(string Name, Expression Index) : Expression;

public abstract record Expression;
public record NumberExpr(int Value) : Expression;
public record VarExpr(string Name) : Expression;
public record BinaryExpr(Expression Left, string Operator, Expression Right) : Expression;
public record ForStmt(
    Statement? Init,
    BinaryExpr? Condition,
    Statement? Increment,
    List<Statement> Body
) : Statement;