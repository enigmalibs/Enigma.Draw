using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class IconResizeTests
{
    [Fact]
    public void AnIcon_ResizesUniformly()
        => Assert.Equal(ResizeMode.Uniform, ShapeCapabilities.GetResizeMode(new IconShape { Id = "i" }));

    [Theory]
    [InlineData(HandleKind.TopLeft, -30, -10)]
    [InlineData(HandleKind.TopRight, 40, -5)]
    [InlineData(HandleKind.BottomLeft, -10, 50)]
    [InlineData(HandleKind.BottomRight, 25, 60)]
    public void EveryCorner_KeepsASquareIconSquare(HandleKind corner, double dx, double dy)
    {
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with { Shapes = [new IconShape { Id = "i", X = 200, Y = 200, Width = 64, Height = 64 }] }),
            ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);
        session.Editor.Select(["i"]);

        HandleKind[] kinds = [.. session.Interaction.Handles.Select(handle => handle.Kind)];
        Assert.DoesNotContain(HandleKind.Left, kinds);
        Assert.DoesNotContain(HandleKind.Top, kinds);

        Point2D from = session.Interaction.Handles.Single(handle => handle.Kind == corner).Screen;
        Point2D to = new(from.X + dx, from.Y + dy);
        session.Interaction.OnPointerPressed(new PointerInput(from, PointerButton.Left));
        session.Interaction.OnPointerMoved(new PointerInput(to));
        session.Interaction.OnPointerReleased(new PointerInput(to, PointerButton.Left));

        Shape resized = session.Editor.Document.Shapes[0];
        Assert.NotEqual(64, resized.Width);
        Assert.Equal(resized.Width, resized.Height);
    }
}
