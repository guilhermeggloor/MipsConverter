namespace MipsConverter.Core.Generator;

public static class PseudoExpander
{
    public static List<string> Expand(List<string> mipsLines)
    {
        var result = new List<string>();

        foreach (var line in mipsLines)
        {
            string trimmed = line.Trim();

            if (trimmed.StartsWith("move "))
            {
                var p = trimmed[5..].Split(',', StringSplitOptions.TrimEntries);
                result.Add($"    addu {p[0]}, $zero, {p[1]}");
            }
            else if (trimmed.StartsWith("li "))
            {
                var p = trimmed[3..].Split(',', StringSplitOptions.TrimEntries);
                int val = int.Parse(p[1]);
                if (val is >= -32768 and <= 32767)
                {
                    result.Add($"    addiu {p[0]}, $zero, {val}");
                }
                else
                {
                    result.Add($"    lui {p[0]}, {(val >> 16) & 0xFFFF}");
                    result.Add($"    ori {p[0]}, {p[0]}, {val & 0xFFFF}");
                }
            }
            else if (trimmed.StartsWith("mul "))
            {
                var p = trimmed[4..].Split(',', StringSplitOptions.TrimEntries);
                result.Add($"    mult {p[1]}, {p[2]}");
                result.Add($"    mflo {p[0]}");
            }
            else if (trimmed.StartsWith("div "))
            {
                var p = trimmed[4..].Split(',', StringSplitOptions.TrimEntries);
                if (p.Length == 3)
                {
                    result.Add($"    div {p[1]}, {p[2]}");
                    result.Add($"    mflo {p[0]}");
                }
                else result.Add(line);
            }
            else if (trimmed.StartsWith("blt "))
            {
                var p = trimmed[4..].Split(',', StringSplitOptions.TrimEntries);
                result.Add($"    slt $at, {p[0]}, {p[1]}");
                result.Add($"    bne $at, $zero, {p[2]}");
            }
            else if (trimmed.StartsWith("bgt "))
            {
                var p = trimmed[4..].Split(',', StringSplitOptions.TrimEntries);
                result.Add($"    slt $at, {p[1]}, {p[0]}");
                result.Add($"    bne $at, $zero, {p[2]}");
            }
            else if (trimmed.StartsWith("ble "))
            {
                var p = trimmed[4..].Split(',', StringSplitOptions.TrimEntries);
                result.Add($"    slt $at, {p[1]}, {p[0]}");
                result.Add($"    beq $at, $zero, {p[2]}");
            }
            else if (trimmed.StartsWith("bge "))
            {
                var p = trimmed[4..].Split(',', StringSplitOptions.TrimEntries);
                result.Add($"    slt $at, {p[0]}, {p[1]}");
                result.Add($"    beq $at, $zero, {p[2]}");
            }
            else
            {
                result.Add(line);
            }
        }

        return result;
    }
}