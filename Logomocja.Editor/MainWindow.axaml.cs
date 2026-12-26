using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Logomocja.Core;
using Logomocja.Runtime;

namespace Logomocja.Editor;

public partial class MainWindow : Window
{
    private const string DefaultCode = """
        oto kwadrat(bok) {
            powtórz (4) {
                np(bok)
                pw(90)
            }
        }

        start {
            kolor_pisaka(20, 120, 220)
            grubość(2)
            powtórz (6) {
                kwadrat(80)
                pw(60)
            }
            pisz("Gotowe!")
        }
        """;

    private static readonly InterpreterOptions Limits = new(MaxDrawables: 100_000, MaxOutputLength: 1_000_000);

    public MainWindow()
    {
        InitializeComponent();
        CodeEditor.Text = DefaultCode;
    }

    private void OnRunClick(object? sender, RoutedEventArgs e)
    {
        var world = new World();
        var output = new StringWriter();

        using var source = new StringReader(CodeEditor.Text ?? string.Empty);
        RunResult result = new ProgramRunner(Limits).Run(source, world, output);
        if (result.ErrorMessage is not null)
        {
            output.WriteLine(result.ErrorMessage);
        }

        try
        {
            world.Render(new AvaloniaCanvasRenderer(DrawingCanvas, world.Canvas.Background));
            OutputBox.Text = output.ToString();
        }
        catch (OutOfMemoryException)
        {
            DrawingCanvas.Children.Clear();
            OutputBox.Text = "Wynik programu nie mieści się w pamięci edytora.";
        }
    }

    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        DrawingCanvas.Children.Clear();
        OutputBox.Text = string.Empty;
    }
}