using MipsConverter.Core.Parser;

namespace MipsConverter.Core.Generator;

public class MipsGenerator
{
    private readonly Dictionary<string, string> _varRegisters = new();
    private readonly List<string> _lines = new();
    private int _nextSavedReg = 0;
    private int _tempReg = 0;
    private int _labelCount = 0;

    public List<string> Generate(List<Statement> statements)
    {
        _lines.Add(".text");
        _lines.Add(".globl main");
        _lines.Add("main:");

        GenerateBlock(statements);

        _lines.Add("    # Encerra o programa no MARS");
        _lines.Add("    li $v0, 10");
        _lines.Add("    syscall");
        return _lines;
    }

    private void GenerateBlock(List<Statement> statements)
    {
        foreach (var stmt in statements)
            GenerateStatement(stmt);
    }

    private void GenerateStatement(Statement stmt)
    {
        switch (stmt)
        {
            case VarDecl decl:
                string reg = AllocateVar(decl.Name);
                _lines.Add($"    # int {decl.Name} -> {reg}");
                string resReg = EvalExpr(decl.Value);
                _lines.Add($"    move {reg}, {resReg}");
                _tempReg = 0;
                break;

            case Assignment assign:
                if (!_varRegisters.TryGetValue(assign.Name, out string? targetReg))
                    throw new Exception($"Variável não declarada: '{assign.Name}'");
                _lines.Add($"    # {assign.Name} = ...");
                string valReg = EvalExpr(assign.Value);
                _lines.Add($"    move {targetReg}, {valReg}");
                _tempReg = 0;
                break;

            case IfStmt ifStmt:
                GenerateIf(ifStmt);
                break;

            case WhileStmt whileStmt:
                GenerateWhile(whileStmt);
                break;

            case ForStmt forStmt:
                GenerateFor(forStmt);
                break;
        }
    }

    private void GenerateIf(IfStmt stmt)
    {
        int id = _labelCount++;
        string elseLabel = $"L_else_{id}";
        string endLabel = $"L_end_if_{id}";

        _lines.Add($"    # if ({stmt.Condition.Operator})");
        EmitBranchIfFalse(stmt.Condition, stmt.ElseBody is not null ? elseLabel : endLabel);

        GenerateBlock(stmt.ThenBody);

        if (stmt.ElseBody is not null)
        {
            _lines.Add($"    j {endLabel}");
            _lines.Add($"{elseLabel}:");
            GenerateBlock(stmt.ElseBody);
        }

        _lines.Add($"{endLabel}:");
    }

    private void GenerateWhile(WhileStmt stmt)
    {
        int id = _labelCount++;
        string startLabel = $"L_while_start_{id}";
        string endLabel = $"L_while_end_{id}";

        _lines.Add($"{startLabel}:");
        _lines.Add($"    # while ({stmt.Condition.Operator})");
        EmitBranchIfFalse(stmt.Condition, endLabel);

        GenerateBlock(stmt.Body);

        _lines.Add($"    j {startLabel}");
        _lines.Add($"{endLabel}:");
    }

    private void GenerateFor(ForStmt stmt)
    {
        int id = _labelCount++;
        string startLabel = $"L_for_start_{id}";
        string endLabel = $"L_for_end_{id}";

        if (stmt.Init is not null)
        {
            _lines.Add("    # for (init)");
            GenerateStatement(stmt.Init);
        }

        _lines.Add($"{startLabel}:");

        if (stmt.Condition is not null)
        {
            _lines.Add($"    # for (cond: {stmt.Condition.Operator})");
            EmitBranchIfFalse(stmt.Condition, endLabel);
        }

        GenerateBlock(stmt.Body);

        if (stmt.Increment is not null)
        {
            _lines.Add("    # for (step)");
            GenerateStatement(stmt.Increment);
        }

        _lines.Add($"    j {startLabel}");
        _lines.Add($"{endLabel}:");
    }

    private void EmitBranchIfFalse(BinaryExpr cond, string targetLabel)
    {
        string leftReg = EvalExpr(cond.Left);
        string rightReg = EvalExpr(cond.Right);

        // Inverte o operador para pular quando a condição for falsa
        string branchOp = cond.Operator switch
        {
            "==" => "bne",
            "!=" => "beq",
            "<"  => "bge",
            "<=" => "bgt",
            ">"  => "ble",
            ">=" => "blt",
            _ => throw new Exception($"Operador relacional inválido: {cond.Operator}")
        };

        _lines.Add($"    {branchOp} {leftReg}, {rightReg}, {targetLabel}");
        _tempReg = 0;
    }

    private string AllocateVar(string name)
    {
        if (_varRegisters.ContainsKey(name))
            throw new Exception($"Variável já declarada: '{name}'");
        if (_nextSavedReg > 7)
            throw new Exception("Limite de 8 variáveis ($s0-$s7) atingido no protótipo.");

        string reg = $"$s{_nextSavedReg++}";
        _varRegisters[name] = reg;
        return reg;
    }

    private string EvalExpr(Expression expr)
    {
        switch (expr)
        {
            case NumberExpr num:
                string nReg = $"$t{_tempReg++}";
                _lines.Add($"    li {nReg}, {num.Value}");
                return nReg;

            case VarExpr v:
                if (!_varRegisters.TryGetValue(v.Name, out string? sReg))
                    throw new Exception($"Variável não declarada: '{v.Name}'");
                string vReg = $"$t{_tempReg++}";
                _lines.Add($"    move {vReg}, {sReg}");
                return vReg;

            case BinaryExpr bin:
                string leftReg = EvalExpr(bin.Left);
                string rightReg = EvalExpr(bin.Right);
                string op = bin.Operator switch
                {
                    "+" => "add",
                    "-" => "sub",
                    "*" => "mul",
                    "/" => "div",
                    _ => throw new Exception($"Operador inválido: {bin.Operator}")
                };
                _lines.Add($"    {op} {leftReg}, {leftReg}, {rightReg}");
                _tempReg--;
                return leftReg;

            default:
                throw new Exception("Expressão não suportada.");
        }
    }
}