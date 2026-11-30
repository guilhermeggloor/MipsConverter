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

    private Statement ParseVarDecl(bool expectSemicolon)
    {
        Eat(TokenType.IntKeyword);
        string name = Eat(TokenType.Identifier).Value;

        // Declaração de array: int v[5]; ou int v[3] = {10, 20, 30};
        if (Current.Type == TokenType.LBracket)
        {
            Eat(TokenType.LBracket);
            int size = int.Parse(Eat(TokenType.Number).Value);
            Eat(TokenType.RBracket);

            List<int>? initialValues = null;
            if (Current.Type == TokenType.Assign)
            {
                Eat(TokenType.Assign);
                Eat(TokenType.LBrace);
                initialValues = new List<int>();
                if (Current.Type != TokenType.RBrace)
                {
                    initialValues.Add(int.Parse(Eat(TokenType.Number).Value));
                    while (Current.Type == TokenType.Comma)
                    {
                        Eat(TokenType.Comma);
                        initialValues.Add(int.Parse(Eat(TokenType.Number).Value));
                    }
                }
                Eat(TokenType.RBrace);
            }

            if (expectSemicolon) Eat(TokenType.Semicolon);
            return new ArrayDecl(name, size, initialValues);
        }

        // Declaração de variável comum: int x = 10;
        Eat(TokenType.Assign);
        var expr = ParseExpression();
        if (expectSemicolon) Eat(TokenType.Semicolon);
        return new VarDecl(name, expr);
    }

    private Statement ParseAssignment(bool expectSemicolon)
    {
        string varName = Eat(TokenType.Identifier).Value;

        // Escrita em array: v[i] = expr;
        if (Current.Type == TokenType.LBracket)
        {
            Eat(TokenType.LBracket);
            var index = ParseExpression();
            Eat(TokenType.RBracket);
            Eat(TokenType.Assign);
            var arrValue = ParseExpression();
            if (expectSemicolon) Eat(TokenType.Semicolon);
            return new ArrayAssignment(varName, index, arrValue);
        }

        // Atribuição comum: x = expr;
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
        {
            string name = Eat(TokenType.Identifier).Value;

            // Leitura de array: v[i]
            if (Current.Type == TokenType.LBracket)
            {
                Eat(TokenType.LBracket);
                var index = ParseExpression();
                Eat(TokenType.RBracket);
                return new ArrayAccessExpr(name, index);
            }

            return new VarExpr(name);
        }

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