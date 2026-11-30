using MipsConverter.Core.Parser;

namespace MipsConverter.Core.Generator;

public class MipsGenerator
{
    private readonly Dictionary<string, string> _varRegisters = new();
    private readonly HashSet<string> _arrays = new();
    private readonly List<string> _dataLines = new();
    private readonly List<string> _lines = new();
    private int _nextSavedReg = 0;
    private int _tempReg = 0;
    private int _labelCount = 0;

    public List<string> Generate(List<Statement> statements)
    {
        GenerateBlock(statements);

        var output = new List<string>();
        if (_dataLines.Count > 0)
        {
            output.Add(".data");
            output.AddRange(_dataLines);
            output.Add("");
        }

        output.Add(".text");
        output.Add(".globl main");
        output.Add("main:");
        output.AddRange(_lines);
        output.Add("    # Encerra o programa no MARS");
        output.Add("    li $v0, 10");
        output.Add("    syscall");

        return output;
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

            case ArrayDecl arrDecl:
                if (_arrays.Contains(arrDecl.Name))
                    throw new Exception($"Vetor já declarado: '{arrDecl.Name}'");
                _arrays.Add(arrDecl.Name);

                if (arrDecl.InitialValues is not null && arrDecl.InitialValues.Count > 0)
                {
                    string values = string.Join(", ", arrDecl.InitialValues);
                    _dataLines.Add($"    {arrDecl.Name}: .word {values}");
                }
                else
                {
                    _dataLines.Add($"    {arrDecl.Name}: .space {arrDecl.Size * 4}");
                }
                break;

            case ArrayAssignment arrAssign:
                if (!_arrays.Contains(arrAssign.Name))
                    throw new Exception($"Vetor não declarado: '{arrAssign.Name}'");

                _lines.Add($"    # {arrAssign.Name}[...] = ...");
                string arrValReg = EvalExpr(arrAssign.Value);
                string idxReg = EvalExpr(arrAssign.Index);
                _lines.Add($"    sll {idxReg}, {idxReg}, 2");       // índice * 4 bytes
                string addrReg = $"$t{_tempReg++}";
                _lines.Add($"    la {addrReg}, {arrAssign.Name}");    // endereço base do vetor
                _lines.Add($"    add {addrReg}, {addrReg}, {idxReg}");
                _lines.Add($"    sw {arrValReg}, 0({addrReg})");      // grava na memória
                _tempReg = 0;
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

            case ArrayAccessExpr arrAccess:
                if (!_arrays.Contains(arrAccess.Name))
                    throw new Exception($"Vetor não declarado: '{arrAccess.Name}'");

                string idxReg = EvalExpr(arrAccess.Index);
                _lines.Add($"    sll {idxReg}, {idxReg}, 2");         // índice * 4 bytes
                string addrReg = $"$t{_tempReg++}";
                _lines.Add($"    la {addrReg}, {arrAccess.Name}");    // endereço base do vetor
                _lines.Add($"    add {idxReg}, {addrReg}, {idxReg}");
                _tempReg--;
                _lines.Add($"    lw {idxReg}, 0({idxReg})");          // lê da memória
                return idxReg;

            default:
                throw new Exception("Expressão não suportada.");
        }
    }
}