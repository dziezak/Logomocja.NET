using System;
using System.IO;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Logomocja.Core;
using Logomocja.Language.Ast;
using Logomocja.Language.Lexing;
using Logomocja.Language.Parsing;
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

    public MainWindow()
    {
        InitializeComponent();
        CodeEditor.Text = DefaultCode;
    }

    private void OnRunClick(object? sender, RoutedEventArgs e)
    {
        var world = new World();
        var output = new StringWriter();
        string code = CodeEditor.Text ?? string.Empty;

        try
        {
            using var reader = new StringReader(code);
            var lexer = new Lexer(reader);
            var parser = new Parser(lexer);
            ProgramNode program = parser.ParseProgram();

            var interpreter = new Interpreter(world, output, BuiltinRegistry.Create());
            interpreter.Execute(program);
        }
        catch (LexerException ex)
        {
            output.WriteLine(ex.Message);
        }
        catch (ParserException ex)
        {
            output.WriteLine($"Błąd składni (linia {ex.Position.Line}, kol. {ex.Position.Column}): {ex.Message}");
        }
        catch (RuntimeError ex)
        {
            string kind = ex.Kind == RuntimeErrorKind.Type ? "typu" : "wykonania";
            output.WriteLine($"Błąd {kind} (linia {ex.Position.Line}, kol. {ex.Position.Column}): {ex.Message}");
        }
        catch (Exception ex)
        {
            output.WriteLine($"Błąd wewnętrzny: {ex.Message}");
        }
        finally
        {
            var renderer = new AvaloniaCanvasRenderer(DrawingCanvas, world.Canvas.Background);
            world.Render(renderer);
            OutputBox.Text = output.ToString();
        }
    }

    private void OnClearClick(object? sender, RoutedEventArgs e)
    {
        DrawingCanvas.Children.Clear();
        OutputBox.Text = string.Empty;
    }
}