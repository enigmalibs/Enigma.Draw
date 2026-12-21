using System.Collections.Generic;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Export;

public sealed class DiagramExportTests
{
    private static readonly DiagramDocument Two = DiagramDocument.Empty with
    {
        Shapes = [new GeometricShape { Id = "a", Width = 100, Height = 50 }, new GeometricShape { Id = "b", X = 300, Width = 100, Height = 50 }, new GeometricShape { Id = "c", Y = 300 }],
        Connectors = [new Connector { Id = "k", Source = ConnectorEnd.Attached("a"), Target = ConnectorEnd.Attached("b") }],
    };

    [Fact]
    public void TheBounds_AreTheContentPlusTheMargin()
    {
        DiagramDocument one = DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", X = 0, Y = 0, Width = 100, Height = 50 }] };

        Assert.Equal(new Rect2D(-16, -16, 132, 82), DiagramExport.ContentBounds(one, ApproximateTextMeasurer.Instance));
        Assert.Null(DiagramExport.ContentBounds(DiagramDocument.Empty, ApproximateTextMeasurer.Instance));
    }

    [Fact]
    public void ARotatedShape_CountsByItsCorners()
    {
        DiagramDocument one = DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a", Width = 100, Height = 100, Rotation = 45 }] };

        Assert.True(DiagramExport.ContentBounds(one, ApproximateTextMeasurer.Instance)!.Value.Width > 140 + 32);
    }

    [Fact]
    public void TheScope_IsTheDocument_OrTheSelection()
    {
        Assert.Same(Two, DiagramExport.Scope(Two, null));
        Assert.Same(Two, DiagramExport.Scope(Two, new HashSet<string>()));

        DiagramDocument selection = DiagramExport.Scope(Two, new HashSet<string> { "a", "b" });

        Assert.Equal(["a", "b"], selection.Shapes.ConvertAll(shape => shape.Id));
        Assert.Single(selection.Connectors);
    }
}
