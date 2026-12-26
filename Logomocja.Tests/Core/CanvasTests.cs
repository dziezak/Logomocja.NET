using Logomocja.Core;

namespace Logomocja.Tests.Core;

public sealed class CanvasTests
{
    [Fact]
    public void Circle_IsDrawnOnlyWithPenDown()
    {
        var turtle = new Turtle("a");

        Drawable circle = Assert.IsType<Circle>(turtle.Circle(5));
        var renderer = new TestRenderer();
        circle.Draw(renderer);
        turtle.IsPenDown = false;

        Assert.Equal(["Circle"], renderer.Order);
        Assert.Null(turtle.Circle(5));
    }

    [Fact]
    public void FillCircle_UsesFillColorAndIsDrawnOnlyWithPenDown()
    {
        var turtle = new Turtle("a")
        {
            PenColor = new Color(9, 9, 9),
            FillColor = new Color(1, 2, 3),
        };
        turtle.SetPosition(new Position(4, 5));

        var renderer = new TestRenderer();
        turtle.FillCircle(6)!.Draw(renderer);
        turtle.IsPenDown = false;

        Assert.Equal(new TestRenderer.DiscCall(new Position(4, 5), 6, new Color(1, 2, 3)), Assert.Single(renderer.Discs));
        Assert.Equal(new Position(4, 5), turtle.Pos);
        Assert.Null(turtle.FillCircle(6));
    }

    [Fact]
    public void SetPosition_AddsPointToFilledPath()
    {
        var turtle = new Turtle("a");
        turtle.BeginFill();
        turtle.SetPosition(new Position(1, 0));
        turtle.SetPosition(new Position(1, 1));

        var renderer = new TestRenderer();
        turtle.EndFill()!.Draw(renderer);

        Assert.Equal([new Position(0, 0), new Position(1, 0), new Position(1, 1)], Assert.Single(renderer.Polygons));
    }

    [Fact]
    public void FillPointCount_CountsOnlyTheOpenFigure()
    {
        var turtle = new Turtle("a");
        turtle.Forward(1);
        Assert.Equal(0, turtle.FillPointCount);

        turtle.BeginFill();
        turtle.Forward(1);
        turtle.IsPenDown = false;
        turtle.Forward(1);
        Assert.Equal(3, turtle.FillPointCount);

        turtle.EndFill();
        Assert.Equal(0, turtle.FillPointCount);
    }

    [Fact]
    public void Count_FollowsAddedAndRemovedElements()
    {
        var world = new World();
        world.CreateTurtle("a");
        world.Do("a", t => t.Forward(1));
        world.Do("logi", t => t.Forward(1));
        Assert.Equal(2, world.Canvas.Count);

        world.Canvas.ClearBy("a");
        Assert.Equal(1, world.Canvas.Count);

        world.Canvas.Clear();
        Assert.Equal(0, world.Canvas.Count);
    }

    [Fact]
    public void CreateTurtleWithState_SetsEverythingAndRejectsDuplicate()
    {
        var world = new World();

        Turtle turtle = world.CreateTurtle("a", new Position(1, 2), -90, new Color(1, 2, 3));

        Assert.Equal((new Position(1, 2), 270f, new Color(1, 2, 3)), (turtle.Pos, turtle.Heading, turtle.PenColor));
        Assert.Same(turtle, world.FindTurtle("a"));
        Assert.Null(world.FindTurtle("b"));
        Assert.Throws<DuplicateTurtleException>(() => world.CreateTurtle("a", new Position(0, 0), 0, Color.Black));
    }
}
