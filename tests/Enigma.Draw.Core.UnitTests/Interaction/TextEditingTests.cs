using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Interaction;

public sealed class TextEditingTests
{
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new GeometricShape { Id = "a", X = 100, Y = 100, Text = "Old" },
                new GeometricShape { Id = "b", X = 400, Y = 100 },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    private static readonly TextEditTarget A = new("a", TextEditPart.ShapeText);

    public TextEditingTests() => _session.Viewport.Size = new Size2D(800, 600);

    [Fact]
    public void Commit_ChangesTheText_AsOneStep_AndClosesTheEditor()
    {
        Assert.Equal("Old", TextEditing.GetText(_session.Editor.Document, A));

        TextEditTarget? next = TextEditing.Commit(_session, A, "New\nline", CommitReason.Enter);

        Assert.Null(next);
        Assert.Equal("New\nline", TextEditing.GetText(_session.Editor.Document, A));
        _session.Editor.Undo();
        Assert.Equal("Old", TextEditing.GetText(_session.Editor.Document, A));
    }

    [Fact]
    public void CommittingTheSameText_AddsNoHistory()
    {
        TextEditing.Commit(_session, A, "Old", CommitReason.FocusLost);

        Assert.False(_session.Editor.CanUndo);
    }

    [Fact]
    public void TheEditor_GoesOverTheShape()
        => Assert.Equal(new Rect2D(100, 100, 120, 60), TextEditing.GetWorldBounds(_session, A));

    [Fact]
    public void ADoubleClickOnAShape_RequestsItsTextEdit()
    {
        TextEditTarget? requested = null;
        _session.Interaction.TextEditRequested += (_, target) => requested = target;

        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(110, 110), PointerButton.Left, ClickCount: 1));
        _session.Interaction.OnPointerReleased(new PointerInput(new Point2D(110, 110), PointerButton.Left));
        Assert.Null(requested);

        _session.Interaction.OnPointerPressed(new PointerInput(new Point2D(110, 110), PointerButton.Left, ClickCount: 2));
        _session.Interaction.OnPointerReleased(new PointerInput(new Point2D(110, 110), PointerButton.Left));

        Assert.Equal(A, requested);
        Assert.Equal(["a"], _session.Editor.Selection);
    }

    [Fact]
    public void RequestTextEdit_NeedsExactlyOneGeometricShape()
    {
        int requests = 0;
        _session.Interaction.TextEditRequested += (_, _) => requests++;

        Assert.False(_session.Interaction.RequestTextEdit());

        _session.Editor.Select(["a", "b"]);
        Assert.False(_session.Interaction.RequestTextEdit());

        _session.Editor.Select(["b"]);
        Assert.True(_session.Interaction.RequestTextEdit());
        Assert.Equal(1, requests);
    }

    [Fact]
    public void FontOf_AShapesText_IsItsSizeAndFamily_AndOtherPartsKeepTheirFixedSize()
    {
        _session.Editor.UpdateShape("a", shape => ((GeometricShape)shape) with { FontSize = 30, FontFamily = "DejaVu Serif" });

        Assert.Equal(new TextStyle(30, FontFamily: "DejaVu Serif"), TextEditing.FontOf(_session.Editor.Document, A));
        Assert.Equal(new TextStyle(13), TextEditing.FontOf(_session.Editor.Document, new TextEditTarget("b", TextEditPart.ShapeText)));
        Assert.Equal(new TextStyle(DiagramRenderer.ConnectorLabelFontSize), TextEditing.FontOf(_session.Editor.Document, new TextEditTarget("c", TextEditPart.ConnectorLabel)));
        Assert.Equal(new TextStyle(13), TextEditing.FontOf(_session.Editor.Document, new TextEditTarget("missing", TextEditPart.ShapeText)));
    }
}
