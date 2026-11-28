using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using MipsConverter.Core;

namespace MipsConverter.Gui;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        CCodeInput.Text = """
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

        UpdateMips();
    }

    private void OnInputChanged(object? sender, RoutedEventArgs e)
    {
        UpdateMips();
    }

    private void UpdateMips()
    {
        if (CCodeInput is null || MipsOutput is null || PseudoCheckBox is null || StatusText is null)
            return;

        string code = CCodeInput.Text ?? string.Empty;
        bool allowPseudo = PseudoCheckBox.IsChecked ?? true;

        if (string.IsNullOrWhiteSpace(code))
        {
            MipsOutput.Text = string.Empty;
            StatusText.Text = "Aguardando código C...";
            return;
        }

        try
        {
            MipsOutput.Text = MipsTranspiler.Convert(code, allowPseudo);
            MipsOutput.Foreground = SolidColorBrush.Parse("#4EC9B0");
            StatusText.Text = allowPseudo
                ? "Convertido com sucesso (Modo: Com Pseudoinstruções)"
                : "Convertido com sucesso (Modo: MIPS Puro)";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Sintaxe incompleta ou inválida: {ex.Message}";
        }
    }
}