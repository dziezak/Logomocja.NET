namespace Logomocja.Core;

public sealed class Circle : Drawable
{
    public Position Center { get; }
    public float Radius { get; }

    public Circle(string turtle, Position center, float radius, Color color, float thickness)
        : base(turtle, color, thickness)
    {
        Center = center;
        Radius = radius;
    }

    public override void Draw(IRenderer r) => r.DrawCircle(Center, Radius, Color, Thickness);
}