namespace MipsConverter.Core.Lexer;

public enum TokenType
{
    IntKeyword, IfKeyword, ElseKeyword, WhileKeyword, ForKeyword,
    Identifier, Number,
    Assign, Plus, Minus, Star, Slash,
    EqualEqual, NotEqual, Less, LessEqual, Greater, GreaterEqual,
    LParen, RParen, LBrace, RBrace, LBracket, RBracket, Comma, Semicolon, Eof
}

public record Token(TokenType Type, string Value);