namespace MipsConverter.Core.Lexer;

public class Lexer
{
    private readonly string _input;
    private int _pos;

    public Lexer(string input) => _input = input;

    private char Peek(int offset = 0) =>
        (_pos + offset) < _input.Length ? _input[_pos + offset] : '\0';

    public List<Token> Tokenize()
    {
        var tokens = new List<Token>();

        while (_pos < _input.Length)
        {
            char c = _input[_pos];

            if (char.IsWhiteSpace(c)) { _pos++; continue; }

            if (char.IsLetter(c) || c == '_')
            {
                int start = _pos;
                while (_pos < _input.Length && (char.IsLetterOrDigit(_input[_pos]) || _input[_pos] == '_'))
                    _pos++;

                string word = _input[start.._pos];
                var type = word switch
                {
                    "int" => TokenType.IntKeyword,
                    "if" => TokenType.IfKeyword,
                    "else" => TokenType.ElseKeyword,
                    "while" => TokenType.WhileKeyword,
                    "for" => TokenType.ForKeyword,
                    _ => TokenType.Identifier
                };
                tokens.Add(new Token(type, word));
                continue;
            }

            if (char.IsDigit(c))
            {
                int start = _pos;
                while (_pos < _input.Length && char.IsDigit(_input[_pos]))
                    _pos++;

                tokens.Add(new Token(TokenType.Number, _input[start.._pos]));
                continue;
            }

            // Operadores de 2 caracteres
            if (c == '=' && Peek(1) == '=') { tokens.Add(new Token(TokenType.EqualEqual, "==")); _pos += 2; continue; }
            if (c == '!' && Peek(1) == '=') { tokens.Add(new Token(TokenType.NotEqual, "!=")); _pos += 2; continue; }
            if (c == '<' && Peek(1) == '=') { tokens.Add(new Token(TokenType.LessEqual, "<=")); _pos += 2; continue; }
            if (c == '>' && Peek(1) == '=') { tokens.Add(new Token(TokenType.GreaterEqual, ">=")); _pos += 2; continue; }

            Token? single = c switch
            {
                '=' => new Token(TokenType.Assign, "="),
                '<' => new Token(TokenType.Less, "<"),
                '>' => new Token(TokenType.Greater, ">"),
                '+' => new Token(TokenType.Plus, "+"),
                '-' => new Token(TokenType.Minus, "-"),
                '*' => new Token(TokenType.Star, "*"),
                '/' => new Token(TokenType.Slash, "/"),
                '(' => new Token(TokenType.LParen, "("),
                ')' => new Token(TokenType.RParen, ")"),
                '{' => new Token(TokenType.LBrace, "{"),
                '}' => new Token(TokenType.RBrace, "}"),
                '[' => new Token(TokenType.LBracket, "["),
                ']' => new Token(TokenType.RBracket, "]"),
                ',' => new Token(TokenType.Comma, ","),
                ';' => new Token(TokenType.Semicolon, ";"),
                _ => null
            };

            if (single is null)
                throw new Exception($"Caractere inesperado: '{c}'");

            tokens.Add(single);
            _pos++;
        }

        tokens.Add(new Token(TokenType.Eof, ""));
        return tokens;
    }
}