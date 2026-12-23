using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Logomocja.Core;
using AvaloniaCanvas = Avalonia.Controls.Canvas;
using CoreColor = Logomocja.Core.Color;
using MediaColor = Avalonia.Media.Color;

namespace Logomocja.Editor;

public sealed class AvaloniaCanvasRenderer : IRenderer
{
    private readonly AvaloniaCanvas _canvas;
    private readonly double _originX;
    private readonly double _originY;

    public AvaloniaCanvasRenderer(AvaloniaCanvas canvas, CoreColor background)
    {
        _canvas = canvas;
        _originX = (canvas.Bounds.Width > 0 ? canvas.Bounds.Width : 600) / 2.0;
        _originY = (canvas.Bounds.Height > 0 ? canvas.Bounds.Height : 500) / 2.0;

        _canvas.Children.Clear();
        _canvas.Background = new SolidColorBrush(ToMediaColor(background));
    }

    public void DrawLine(Position a, Position b, CoreColor c, float thickness)
    {
        var line = new Line
        {
            StartPoint = ToPoint(a),
            EndPoint = ToPoint(b),
            Stroke = new SolidColorBrush(ToMediaColor(c)),
            StrokeThickness = thickness,
            StrokeLineCap = PenLineCap.Round,
        };
        _canvas.Children.Add(line);
    }

    public void DrawCircle(Position center, float radius, CoreColor c, float thickness)
    {
        var p = ToPoint(center);
        var ellipse = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Stroke = new SolidColorBrush(ToMediaColor(c)),
            StrokeThickness = thickness,
            Fill = Brushes.Transparent,
        };
        AvaloniaCanvas.SetLeft(ellipse, p.X - radius);
        AvaloniaCanvas.SetTop(ellipse, p.Y - radius);
        _canvas.Children.Add(ellipse);
    }

    public void FillPolygon(IReadOnlyList<Position> pts, CoreColor fill)
    {
        var polygon = new Polygon
        {
            Points = [.. pts.Select(ToPoint)],
            Fill = new SolidColorBrush(ToMediaColor(fill)),
        };
        _canvas.Children.Add(polygon);
    }

    public void FillCircle(Position center, float radius, CoreColor fill)
    {
        var p = ToPoint(center);
        var ellipse = new Ellipse
        {
            Width = radius * 2,
            Height = radius * 2,
            Fill = new SolidColorBrush(ToMediaColor(fill)),
        };
        AvaloniaCanvas.SetLeft(ellipse, p.X - radius);
        AvaloniaCanvas.SetTop(ellipse, p.Y - radius);
        _canvas.Children.Add(ellipse);
    }

    public void DrawTurtle(Position pos, float heading, CoreColor c)
    {
        double rad = heading * Math.PI / 180.0;
        double sin = Math.Sin(rad);
        double cos = Math.Cos(rad);

        Point Rot(double lx, double ly) =>
            ToPoint(new Position(
                (float)(pos.X + lx * cos + ly * sin),
                (float)(pos.Y - lx * sin + ly * cos)));

        var triangle = new Polygon
        {
            Points = [Rot(0, 12), Rot(-7, -8), Rot(7, -8)],
            Fill = new SolidColorBrush(ToMediaColor(c)),
            Opacity = 0.85,
        };
        _canvas.Children.Add(triangle);
    }

    private Point ToPoint(Position p) => new(_originX + p.X, _originY - p.Y);

    private static MediaColor ToMediaColor(CoreColor c) => MediaColor.FromRgb(c.R, c.G, c.B);
}