using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class ShapeBoundsTests
{
    [Fact]
    public void TheBoxOfAShapeRotated90_IsItsBoxTurnedAboutItsCentre()
    {
        GeometricShape shape = new() { Id = "a", X = 100, Y = 100, Width = 120, Height = 60, Rotation = 90 };

        Assert.Equal(new Rect2D(130, 70, 60, 120), ShapeBounds.WorldAabb(shape));
    }

    [Fact]
    public void AnUnrotatedShape_IsItsBounds()
    {
        GeometricShape shape = new() { Id = "a", X = 10, Y = 20 };

        Assert.Equal(shape.Bounds, ShapeBounds.WorldAabb(shape));
        Assert.Equal(new Point2D(10, 20), ShapeBounds.WorldCorners(shape)[0]);
    }

    [Fact]
    public void WorldToLocal_UndoesLocalToWorld()
    {
        GeometricShape shape = new() { Id = "a", X = 100, Y = 50, Rotation = 30 };
        Point2D local = new(15, 25);

        Point2D back = ShapeBounds.WorldToLocal(shape, ShapeBounds.LocalToWorld(shape).Transform(local));

        Assert.Equal(local.X, back.X, 9);
        Assert.Equal(local.Y, back.Y, 9);
    }

    [Fact]
    public void ARotatedShapesTopLeftCorner_TurnsClockwise()
    {
        GeometricShape shape = new() { Id = "a", X = 0, Y = 0, Width = 100, Height = 100, Rotation = 90 };

        // Clockwise on screen (Y down): the top-left corner goes to the top-right.
        Assert.Equal(new Point2D(100, 0), ShapeBounds.WorldCorners(shape)[0]);
    }
}
