using MipsConverter.Core.Lexer;
using MipsConverter.Core.Parser;
using MipsConverter.Core.Generator;

namespace MipsConverter.Core;

public static class MipsTranspiler
{
    public static string Convert(string cCode, bool allowPseudoInstructions = true)
    {
        var tokens = new Lexer.Lexer(cCode).Tokenize();
        var ast = new Parser.Parser(tokens).ParseProgram();
        var mipsLines = new MipsGenerator().Generate(ast);

        if (!allowPseudoInstructions)
            mipsLines = PseudoExpander.Expand(mipsLines);

        return string.Join(Environment.NewLine, mipsLines);
    }
}