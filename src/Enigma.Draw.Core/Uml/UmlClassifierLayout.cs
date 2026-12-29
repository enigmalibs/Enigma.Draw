using System;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Core.Uml;

/// <summary>
/// A part of a classifier, as the layout, hit testing and editing name it.
/// </summary>
public enum UmlPart
{
    /// <summary>The <c>«interface»</c> or <c>«enumeration»</c> keyword.</summary>
    Stereotype,

    /// <summary>The name.</summary>
    Name,

    /// <summary>An attribute, or the attribute compartment.</summary>
    Attribute,

    /// <summary>An operation, or the operation compartment.</summary>
    Operation,

    /// <summary>An enumeration literal, or the literal compartment.</summary>
    Literal,
}

/// <summary>
/// One line of a classifier, in its local coordinates, as wide as the shape.
/// </summary>
/// <param name="Part">What it shows.</param>
/// <param name="Index">Its position in its list; 0 for the keyword and the name.</param>
/// <param name="Bounds">Where it is.</param>
/// <param name="Text">What is drawn.</param>
/// <param name="Style">How.</param>
/// <param name="Centered">Whether it is centred, else drawn from the left inset.</param>
public readonly record struct UmlRow(UmlPart Part, int Index, Rect2D Bounds, string Text, TextStyle Style, bool Centered);

/// <summary>
/// One compartment of a classifier, in its local coordinates.
/// </summary>
/// <param name="Part">The name block, the attributes, the operations or the literals.</param>
/// <param name="Bounds">Where it is.</param>
public readonly record struct UmlCompartment(UmlPart Part, Rect2D Bounds);

/// <summary>
/// The arrangement of a classifier's content.
/// </summary>
/// <param name="MinSize">The smallest box the content fits: the classifier's height, and its narrowest width.</param>
/// <param name="Rows">Its lines, top to bottom.</param>
/// <param name="Compartments">Its compartments, top to bottom.</param>
/// <param name="Scale">How much bigger than at the default font size it is laid out: its font size over 12.</param>
public sealed record UmlLayout(Size2D MinSize, ImmutableArray<UmlRow> Rows, ImmutableArray<UmlCompartment> Compartments, double Scale = 1)
{
    /// <summary>
    /// Gets the left and right text inset, at this layout's scale.
    /// </summary>
    public double PaddingX => UmlClassifierLayout.PaddingX * Scale;

    /// <summary>
    /// Gets the height of one name or member row, at this layout's scale.
    /// </summary>
    public double LineHeight => UmlClassifierLayout.LineHeight * Scale;

    /// <summary>
    /// Gets the space above and below a compartment's rows, at this layout's scale.
    /// </summary>
    public double CompartmentPaddingY => UmlClassifierLayout.CompartmentPaddingY * Scale;
}

/// <summary>
/// Lays out a classifier in UML notation: the name block, then the attributes and operations, or
/// the literals of an enumeration. The constants are the sizes at the default font size (12); a
/// classifier with another font size is laid out with all of them scaled by its size over 12.
/// </summary>
public static class UmlClassifierLayout
{
    /// <summary>The narrowest classifier.</summary>
    public const double MinWidth = 100;

    /// <summary>The left and right text inset.</summary>
    public const double PaddingX = 8;

    /// <summary>The height of one name or member row.</summary>
    public const double LineHeight = 20;

    /// <summary>The height of the keyword row.</summary>
    public const double StereotypeLineHeight = 16;

    /// <summary>The space above and below the name block's rows.</summary>
    public const double NamePaddingY = 6;

    /// <summary>The space above and below a compartment's rows.</summary>
    public const double CompartmentPaddingY = 4;

    /// <summary>The height of a compartment without rows.</summary>
    public const double EmptyCompartmentHeight = 12;

    /// <summary>The size of the name.</summary>
    public const double NameFontSize = 13;

    /// <summary>The size of the keyword.</summary>
    public const double StereotypeFontSize = 11;

    /// <summary>The size of a member or a literal.</summary>
    public const double MemberFontSize = 12;

    /// <summary>
    /// The layout of a classifier.
    /// </summary>
    /// <param name="shape">The classifier.</param>
    /// <param name="measurer">Measures its texts.</param>
    /// <returns>Its rows and compartments, as wide as the shape or its content, whichever is wider.</returns>
    public static UmlLayout Compute(UmlClassifierShape shape, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(measurer);

        // Rows are placed first with no width, then stretched to the final width.
        ImmutableArray<UmlRow>.Builder rows = ImmutableArray.CreateBuilder<UmlRow>();
        ImmutableArray<UmlCompartment>.Builder compartments = ImmutableArray.CreateBuilder<UmlCompartment>();
        double scale = ScaleOf(shape);
        double lineHeight = LineHeight * scale;
        double compartmentPadding = CompartmentPaddingY * scale;
        double y = NamePaddingY * scale;

        if (Keyword(shape.Kind) is { } keyword)
        {
            rows.Add(new UmlRow(UmlPart.Stereotype, 0, new Rect2D(0, y, 0, StereotypeLineHeight * scale), keyword, StereotypeStyle(shape), true));
            y += StereotypeLineHeight * scale;
        }

        rows.Add(new UmlRow(UmlPart.Name, 0, new Rect2D(0, y, 0, lineHeight), shape.Name, NameStyle(shape), true));
        y += lineHeight + (NamePaddingY * scale);
        compartments.Add(new UmlCompartment(UmlPart.Name, new Rect2D(0, 0, 0, y)));

        void Compartment(UmlPart part, int count, Func<int, (string Text, TextStyle Style)> row)
        {
            double top = y;
            double height = count == 0 ? EmptyCompartmentHeight * scale : (2 * compartmentPadding) + (count * lineHeight);

            for (int i = 0; i < count; i++)
            {
                (string text, TextStyle style) = row(i);
                rows.Add(new UmlRow(part, i, new Rect2D(0, top + compartmentPadding + (i * lineHeight), 0, lineHeight), text, style, false));
            }

            compartments.Add(new UmlCompartment(part, new Rect2D(0, top, 0, height)));
            y += height;
        }

        if (shape.Kind == UmlClassifierKind.Enumeration)
        {
            Compartment(UmlPart.Literal, shape.Literals.Count, i => (shape.Literals[i], MemberStyle(shape)));
        }
        else
        {
            Compartment(UmlPart.Attribute, shape.Attributes.Count, i => (UmlMemberText.Display(shape.Attributes[i]), MemberStyle(shape, shape.Attributes[i])));
            Compartment(UmlPart.Operation, shape.Operations.Count, i => (UmlMemberText.Display(shape.Operations[i]), MemberStyle(shape, shape.Operations[i])));
        }

        double widest = rows.Count == 0 ? 0 : rows.Max(row => measurer.Measure(row.Text, row.Style).Width);
        Size2D minSize = new(Math.Max(MinWidth * scale, Math.Ceiling((2 * PaddingX * scale) + widest)), y);
        double width = Math.Max(shape.Width, minSize.Width);

        return new UmlLayout(
            minSize,
            [.. rows.Select(row => row with { Bounds = row.Bounds with { Width = width } })],
            [.. compartments.Select(compartment => compartment with { Bounds = compartment.Bounds with { Width = width } })],
            scale);
    }

    /// <summary>
    /// How much bigger than at the default font size a classifier is laid out.
    /// </summary>
    /// <param name="shape">The classifier.</param>
    /// <returns>Its font size over <see cref="UmlClassifierShape.DefaultFontSize"/>; 1 when its size is not a positive number.</returns>
    public static double ScaleOf(UmlClassifierShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return double.IsFinite(shape.FontSize) && shape.FontSize > 0 ? shape.FontSize / UmlClassifierShape.DefaultFontSize : 1;
    }

    /// <summary>
    /// How a classifier's name is set: bold, italic when abstract, in its font.
    /// </summary>
    /// <param name="shape">The classifier.</param>
    /// <returns>The style.</returns>
    public static TextStyle NameStyle(UmlClassifierShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return new TextStyle(NameFontSize * ScaleOf(shape), Bold: true, Italic: shape.IsAbstract, FontFamily: shape.FontFamily);
    }

    /// <summary>
    /// How a classifier's <c>«interface»</c> or <c>«enumeration»</c> keyword is set.
    /// </summary>
    /// <param name="shape">The classifier.</param>
    /// <returns>The style.</returns>
    public static TextStyle StereotypeStyle(UmlClassifierShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return new TextStyle(StereotypeFontSize * ScaleOf(shape), FontFamily: shape.FontFamily);
    }

    /// <summary>
    /// How a classifier's member or literal row is set: italic when abstract, underlined when static.
    /// </summary>
    /// <param name="shape">The classifier.</param>
    /// <param name="member">The member; <see langword="null"/> for a literal, or a row not typed yet.</param>
    /// <returns>The style.</returns>
    public static TextStyle MemberStyle(UmlClassifierShape shape, UmlMember? member = null)
    {
        ArgumentNullException.ThrowIfNull(shape);

        return new TextStyle(
            MemberFontSize * ScaleOf(shape),
            Italic: member?.IsAbstract ?? false,
            Underline: member?.IsStatic ?? false,
            FontFamily: shape.FontFamily);
    }

    /// <summary>
    /// A classifier sized to its content: its height is the content's, its width at least the
    /// content's; both rounded.
    /// </summary>
    /// <param name="shape">The classifier.</param>
    /// <param name="measurer">Measures its texts.</param>
    /// <returns>The classifier; the same instance when its size was right.</returns>
    public static UmlClassifierShape Normalize(UmlClassifierShape shape, ITextMeasurer measurer)
    {
        ArgumentNullException.ThrowIfNull(shape);

        Size2D minSize = Compute(shape, measurer).MinSize;
        double width = GeometryRounding.Round(Math.Max(shape.Width, minSize.Width));
        double height = GeometryRounding.Round(minSize.Height);

        return width == shape.Width && height == shape.Height ? shape : shape with { Width = width, Height = height };
    }

    /// <summary>
    /// The part of a classifier under a point.
    /// </summary>
    /// <param name="layout">Its layout.</param>
    /// <param name="local">The point, in its local coordinates.</param>
    /// <returns>The row under it; else the compartment, with index −1; else <see langword="null"/>.</returns>
    public static (UmlPart Part, int Index)? HitTest(UmlLayout layout, Point2D local)
    {
        ArgumentNullException.ThrowIfNull(layout);

        foreach (UmlRow row in layout.Rows)
        {
            if (row.Bounds.Contains(local))
            {
                return (row.Part, row.Index);
            }
        }

        foreach (UmlCompartment compartment in layout.Compartments)
        {
            if (compartment.Bounds.Contains(local))
            {
                return (compartment.Part, -1);
            }
        }

        return null;
    }

    /// <summary>
    /// The keyword drawn above a classifier's name.
    /// </summary>
    /// <param name="kind">The kind.</param>
    /// <returns><c>«interface»</c>, <c>«enumeration»</c>, or <see langword="null"/> for a class.</returns>
    public static string? Keyword(UmlClassifierKind kind) => kind switch
    {
        UmlClassifierKind.Interface => "«interface»",
        UmlClassifierKind.Enumeration => "«enumeration»",
        _ => null,
    };
}
