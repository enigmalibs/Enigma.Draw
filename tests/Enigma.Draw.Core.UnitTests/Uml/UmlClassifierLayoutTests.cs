using System;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class UmlClassifierLayoutTests
{
    private static readonly ITextMeasurer Measurer = ApproximateTextMeasurer.Instance;

    internal static UmlClassifierShape Class(int attributes, int operations) => new()
    {
        Id = "c",
        Attributes = [.. Enumerable.Range(0, attributes).Select(i => new UmlMember { Visibility = UmlVisibility.Private, Signature = $"a{i}: int" })],
        Operations = [.. Enumerable.Range(0, operations).Select(i => new UmlMember { Visibility = UmlVisibility.Public, Signature = $"Op{i}()" })],
    };

    [Theory]
    [InlineData(0, 56)]
    [InlineData(1, 88)]
    [InlineData(3, 168)]
    public void AClassesHeight_FollowsItsRows(int rows, double height)
        => Assert.Equal(height, UmlClassifierLayout.Compute(Class(rows, rows), Measurer).MinSize.Height);

    [Fact]
    public void AnInterfacesKeyword_AddsSixteen()
    {
        UmlLayout layout = UmlClassifierLayout.Compute(Class(0, 0) with { Kind = UmlClassifierKind.Interface }, Measurer);

        Assert.Equal(72, layout.MinSize.Height);
        Assert.Equal(new UmlRow(UmlPart.Stereotype, 0, new Rect2D(0, 6, 120, 16), "«interface»", new TextStyle(11), true), layout.Rows[0]);
    }

    [Fact]
    public void AnEnumeration_HasTheNameAndItsLiterals()
    {
        UmlLayout layout = UmlClassifierLayout.Compute(new UmlClassifierShape { Id = "e", Kind = UmlClassifierKind.Enumeration, Literals = ["Red", "Green", "Blue"] }, Measurer);

        Assert.Equal([UmlPart.Name, UmlPart.Literal], layout.Compartments.Select(compartment => compartment.Part));
        Assert.Equal(16 + 32 + 68, layout.MinSize.Height);
        Assert.Equal(["«enumeration»", "Class", "Red", "Green", "Blue"], layout.Rows.Select(row => row.Text));
    }

    [Fact]
    public void TheMinimumWidth_FollowsTheWidestRow()
    {
        Assert.Equal(100, UmlClassifierLayout.Compute(Class(1, 1), Measurer).MinSize.Width);

        UmlClassifierShape wide = Class(0, 0) with { Attributes = [new UmlMember { Signature = new string('x', 30) }] };
        Assert.Equal(Math.Ceiling(16 + (0.6 * 12 * 30)), UmlClassifierLayout.Compute(wide, Measurer).MinSize.Width);
    }

    [Fact]
    public void Rows_AreAsWideAsTheShape_WithTheNotationsStyles()
    {
        UmlClassifierShape shape = Class(0, 0) with
        {
            Width = 300,
            IsAbstract = true,
            Attributes = [new UmlMember { Visibility = UmlVisibility.Public, Signature = "count: int", IsStatic = true }],
            Operations = [new UmlMember { Visibility = UmlVisibility.Protected, Signature = "Area(): double", IsAbstract = true }],
        };

        UmlLayout layout = UmlClassifierLayout.Compute(shape, Measurer);

        Assert.All(layout.Rows, row => Assert.Equal(300, row.Bounds.Width));
        Assert.Equal(new TextStyle(13, Bold: true, Italic: true), layout.Rows[0].Style);
        Assert.True(layout.Rows[0].Centered);
        Assert.Equal(("+ count: int", new TextStyle(12, Underline: true), false), (layout.Rows[1].Text, layout.Rows[1].Style, layout.Rows[1].Centered));
        Assert.Equal(("# Area(): double", new TextStyle(12, Italic: true)), (layout.Rows[2].Text, layout.Rows[2].Style));
    }

    [Fact]
    public void HitTest_FindsARow_ThenACompartment()
    {
        UmlLayout layout = UmlClassifierLayout.Compute(Class(2, 0), Measurer);

        // Name block 0–32; attributes 32–80 (rows at 36 and 56); operations 80–92.
        Assert.Equal((UmlPart.Name, 0), UmlClassifierLayout.HitTest(layout, new Point2D(60, 16)));
        Assert.Equal((UmlPart.Attribute, 1), UmlClassifierLayout.HitTest(layout, new Point2D(10, 60)));
        Assert.Equal((UmlPart.Attribute, -1), UmlClassifierLayout.HitTest(layout, new Point2D(10, 78)));
        Assert.Equal((UmlPart.Operation, -1), UmlClassifierLayout.HitTest(layout, new Point2D(10, 86)));
        Assert.Null(UmlClassifierLayout.HitTest(layout, new Point2D(10, 120)));
    }
}
