using MipsConverter.Core;

bool allowPseudo = !args.Contains("--no-pseudo");
string? filePath = args.FirstOrDefault(a => !a.StartsWith("--"));

string code = filePath is not null
    ? File.ReadAllText(filePath)
    : """
      int i = 0;
      int soma = 0;
      while (i < 5) {
          if (i == 3) {
              soma = soma + 10;
          } else {
              soma = soma + i;
          }
          i = i + 1;
      }
      """;

try
{
    string mips = MipsTranspiler.Convert(code, allowPseudo);
    Console.WriteLine(mips);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Erro de conversão: {ex.Message}");
    Environment.Exit(1);
}