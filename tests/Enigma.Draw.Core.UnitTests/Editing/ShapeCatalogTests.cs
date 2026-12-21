using System;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Editing;

public sealed class ShapeCatalogTests
{
    [Fact]
    public void TheKeys_AreUnique() => Assert.Equal(ShapeCatalog.All.Count, ShapeCatalog.All.Select(template => template.Key).Distinct().Count());

    [Fact]
    public void EveryPrototype_IsAtLeastTheMinimumSize_AtTheOrigin_WithoutAnId()
        => Assert.All(ShapeCatalog.All, template =>
        {
            Assert.True(template.Prototype.Width >= Shape.MinSize && template.Prototype.Height >= Shape.MinSize);
            Assert.Equal(string.Empty, template.Prototype.Id);
            Assert.Equal(0, template.Prototype.X);
            Assert.Equal(0, template.Prototype.Y);
        });

    [Fact]
    public void EveryKind_IsOffered()
    {
        ShapeKind[] offered = [.. ShapeCatalog.All.Select(template => template.Prototype).OfType<GeometricShape>().Select(shape => shape.Kind).Distinct()];

        Assert.Equal(Enum.GetValues<ShapeKind>().Order(), offered.Order());
    }

    [Fact]
    public void TheCategories_HoldTheTablesEntries()
    {
        Assert.Equal(9, ShapeCatalog.ByCategory(ShapeCategory.Standard).Count);
        Assert.Equal(10, ShapeCatalog.ByCategory(ShapeCategory.Flowchart).Count);
        Assert.Equal(5, ShapeCatalog.ByCategory(ShapeCategory.Uml).Count);
        Assert.Equal("flow-decision", ShapeCatalog.ByCategory(ShapeCategory.Flowchart)[2].Key);
    }

    [Fact]
    public void Create_CentresTheShape_AndRounds()
    {
        Shape shape = ShapeCatalog.Create(ShapeCatalog.Find("circle")!, new Point2D(100.333, 50), "id1");

        Assert.Equal("id1", shape.Id);
        Assert.Equal(60.33, shape.X);
        Assert.Equal(10, shape.Y);
        Assert.Equal(80, shape.Width);
    }
}
