namespace Logomocja.Core;

public sealed class FilledCircle : Drawable
{
    public Position Center { get; }
    public float Radius { get; }

    public FilledCircle(string turtle, Position center, float radius, Color fill)
        : base(turtle, fill, 0f)
    {
        Center = center;
        Radius = radius;
    }

    public override void Draw(IRenderer r) => r.FillCircle(Center, Radius, Color);
}
