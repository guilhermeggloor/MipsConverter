using MipsConverter.Core.Lexer;

namespace MipsConverter.Core.Parser;

public class Parser
{
    private readonly List<Token> _tokens;
    private int _pos;

    public Parser(List<Token> tokens) => _tokens = tokens;

    private Token Current => _tokens[_pos];

    private Token Eat(TokenType expected)
    {
        if (Current.Type != expected)
            throw new Exception($"Esperado {expected}, encontrado {Current.Type} ('{Current.Value}')");
        return _tokens[_pos++];
    }

    public List<Statement> ParseProgram()
    {
        var statements = new List<Statement>();
        while (Current.Type != TokenType.Eof)
            statements.Add(ParseStatement());
        return statements;
    }

    private List<Statement> ParseBlock()
    {
        Eat(TokenType.LBrace);
        var statements = new List<Statement>();
        while (Current.Type != TokenType.RBrace && Current.Type != TokenType.Eof)
            statements.Add(ParseStatement());
        Eat(TokenType.RBrace);
        return statements;
    }

    private Statement ParseStatement()
    {
        if (Current.Type == TokenType.IfKeyword) return ParseIf();
        if (Current.Type == TokenType.WhileKeyword) return ParseWhile();
        if (Current.Type == TokenType.ForKeyword) return ParseFor();
        if (Current.Type == TokenType.IntKeyword) return ParseVarDecl(expectSemicolon: true);

        return ParseAssignment(expectSemicolon: true);
    }

    private VarDecl ParseVarDecl(bool expectSemicolon)
    {
        Eat(TokenType.IntKeyword);
        string name = Eat(TokenType.Identifier).Value;
        Eat(TokenType.Assign);
        var expr = ParseExpression();
        if (expectSemicolon) Eat(TokenType.Semicolon);
        return new VarDecl(name, expr);
    }

    private Assignment ParseAssignment(bool expectSemicolon)
    {
        string varName = Eat(TokenType.Identifier).Value;
        Eat(TokenType.Assign);
        var value = ParseExpression();
        if (expectSemicolon) Eat(TokenType.Semicolon);
        return new Assignment(varName, value);
    }

    private ForStmt ParseFor()
    {
        Eat(TokenType.ForKeyword);
        Eat(TokenType.LParen);

        // 1. Inicialização (ex: int i = 0; ou i = 0; ou vazio ;)
        Statement? init = null;
        if (Current.Type == TokenType.IntKeyword)
            init = ParseVarDecl(expectSemicolon: true);
        else if (Current.Type == TokenType.Identifier)
            init = ParseAssignment(expectSemicolon: true);
        else
            Eat(TokenType.Semicolon);

        // 2. Condição (ex: i < 5;)
        BinaryExpr? condition = null;
        if (Current.Type != TokenType.Semicolon)
            condition = ParseCondition();
        Eat(TokenType.Semicolon);

        // 3. Incremento (ex: i = i + 1 — sem ponto e vírgula)
        Statement? increment = null;
        if (Current.Type != TokenType.RParen)
            increment = ParseAssignment(expectSemicolon: false);

        Eat(TokenType.RParen);
        var body = ParseBlock();

        return new ForStmt(init, condition, increment, body);
    }

    private IfStmt ParseIf()
    {
        Eat(TokenType.IfKeyword);
        Eat(TokenType.LParen);
        var condition = ParseCondition();
        Eat(TokenType.RParen);
        var thenBody = ParseBlock();

        List<Statement>? elseBody = null;
        if (Current.Type == TokenType.ElseKeyword)
        {
            Eat(TokenType.ElseKeyword);
            elseBody = ParseBlock();
        }

        return new IfStmt(condition, thenBody, elseBody);
    }

    private WhileStmt ParseWhile()
    {
        Eat(TokenType.WhileKeyword);
        Eat(TokenType.LParen);
        var condition = ParseCondition();
        Eat(TokenType.RParen);
        var body = ParseBlock();

        return new WhileStmt(condition, body);
    }

    private BinaryExpr ParseCondition()
    {
        var left = ParseExpression();

        if (Current.Type is not (TokenType.EqualEqual or TokenType.NotEqual or
            TokenType.Less or TokenType.LessEqual or TokenType.Greater or TokenType.GreaterEqual))
        {
            throw new Exception($"Operador relacional esperado, encontrado '{Current.Value}'");
        }

        string op = _tokens[_pos++].Value;
        var right = ParseExpression();
        return new BinaryExpr(left, op, right);
    }

    private Expression ParseExpression()
    {
        var left = ParseTerm();
        while (Current.Type is TokenType.Plus or TokenType.Minus)
        {
            string op = _tokens[_pos++].Value;
            var right = ParseTerm();
            left = new BinaryExpr(left, op, right);
        }
        return left;
    }

    private Expression ParseTerm()
    {
        var left = ParseFactor();
        while (Current.Type is TokenType.Star or TokenType.Slash)
        {
            string op = _tokens[_pos++].Value;
            var right = ParseFactor();
            left = new BinaryExpr(left, op, right);
        }
        return left;
    }

    private Expression ParseFactor()
    {
        if (Current.Type == TokenType.Number)
            return new NumberExpr(int.Parse(Eat(TokenType.Number).Value));

        if (Current.Type == TokenType.Identifier)
            return new VarExpr(Eat(TokenType.Identifier).Value);

        if (Current.Type == TokenType.LParen)
        {
            Eat(TokenType.LParen);
            var expr = ParseExpression();
            Eat(TokenType.RParen);
            return expr;
        }

        throw new Exception($"Expressão inválida próxima de '{Current.Value}'");
    }
}