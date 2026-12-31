using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
using Enigma.Icons.Phosphor;

namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Makes a document read from an untrusted source safe to edit: invalid elements are dropped, out-of-range
/// values clamped.
/// </summary>
public static class DiagramValidator
{
    /// <summary>
    /// The largest width or height a shape may have.
    /// </summary>
    public const double MaxSize = 100_000;

    /// <summary>
    /// The farthest from the origin a shape's position may be, on either axis.
    /// </summary>
    public const double MaxCoordinate = 1_000_000;

    /// <summary>
    /// Applies the rules, in order: shapes with a missing or duplicate id, or a non-finite geometry value,
    /// are dropped; sizes, positions, rotation and corner radius are brought into range; a null text
    /// becomes empty; connectors with a missing or duplicate id, a missing end, an end with neither a
    /// known shape nor a finite point, or both ends on one shape are dropped; an end naming an unknown
    /// shape but holding a finite point becomes free; null labels become empty. Lines end with a line feed
    /// in every text.
    /// </summary>
    /// <param name="document">The document.</param>
    /// <returns>The same instance when nothing needed changing, otherwise the corrected document.</returns>
    public static DiagramDocument Normalize(DiagramDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);

        bool changed = document.Shapes is null || document.Connectors is null;
        HashSet<string> ids = new(StringComparer.Ordinal);
        HashSet<string> shapeIds = new(StringComparer.Ordinal);

        ImmutableList<Shape>.Builder shapes = ImmutableList.CreateBuilder<Shape>();

        foreach (Shape? shape in document.Shapes ?? [])
        {
            if (shape is null || string.IsNullOrEmpty(shape.Id) || !ids.Add(shape.Id) || !IsFinite(shape))
            {
                changed = true;
                continue;
            }

            Shape normalized = NormalizeShape(shape);
            changed |= !ReferenceEquals(normalized, shape);
            shapeIds.Add(shape.Id);
            shapes.Add(normalized);
        }

        ImmutableList<Connector>.Builder connectors = ImmutableList.CreateBuilder<Connector>();

        foreach (Connector? connector in document.Connectors ?? [])
        {
            Connector? normalized = connector is null || string.IsNullOrEmpty(connector.Id) || ids.Contains(connector.Id)
                ? null
                : NormalizeConnector(connector, shapeIds);

            if (normalized is null)
            {
                changed = true;
                continue;
            }

            ids.Add(normalized.Id);
            changed |= !ReferenceEquals(normalized, connector);
            connectors.Add(normalized);
        }

        return changed
            ? document with { Shapes = shapes.ToImmutable(), Connectors = connectors.ToImmutable() }
            : document;
    }

    private static bool IsFinite(Shape shape)
        => double.IsFinite(shape.X)
           && double.IsFinite(shape.Y)
           && double.IsFinite(shape.Width)
           && double.IsFinite(shape.Height)
           && double.IsFinite(shape.Rotation);

    private static Shape NormalizeShape(Shape shape)
    {
        double width = Math.Clamp(shape.Width, Shape.MinSize, MaxSize);
        double height = Math.Clamp(shape.Height, Shape.MinSize, MaxSize);
        double x = Math.Clamp(shape.X, -MaxCoordinate, MaxCoordinate);
        double y = Math.Clamp(shape.Y, -MaxCoordinate, MaxCoordinate);
        double rotation = GeometryRounding.Round(Angles.Normalize(shape.Rotation));
        rotation = rotation >= 360 ? 0 : rotation;

        Shape result = shape;

        if (width != shape.Width || height != shape.Height || x != shape.X || y != shape.Y || rotation != shape.Rotation)
        {
            result = shape with { X = x, Y = y, Width = width, Height = height, Rotation = rotation };
        }

        return result switch
        {
            GeometricShape geometric => NormalizeGeometric(geometric),
            IconShape icon => NormalizeIcon(icon),
            UmlClassifierShape classifier => NormalizeClassifier(classifier),
            _ => result,
        };
    }

    private static GeometricShape NormalizeGeometric(GeometricShape shape)
    {
        double radius = double.IsFinite(shape.CornerRadius)
            ? Math.Clamp(shape.CornerRadius, 0, Math.Min(shape.Width, shape.Height) / 2)
            : 0;

        double fontSize = double.IsFinite(shape.FontSize)
            ? Math.Clamp(shape.FontSize, GeometricShape.MinFontSize, GeometricShape.MaxFontSize)
            : GeometricShape.DefaultFontSize;
        string? family = string.IsNullOrWhiteSpace(shape.FontFamily) ? null : shape.FontFamily.Trim();

        string text = NormalizeText(shape.Text);

        return radius != shape.CornerRadius || !ReferenceEquals(text, shape.Text) || fontSize != shape.FontSize || family != shape.FontFamily
            ? shape with { CornerRadius = radius, Text = text, FontSize = fontSize, FontFamily = family }
            : shape;
    }

    private static IconShape NormalizeIcon(IconShape shape)
    {
        string icon = string.IsNullOrWhiteSpace(shape.Icon)
            ? IconShape.MissingIcon
            : PhosphorIconNames.TryParse(shape.Icon, out PhosphorIcon known) ? PhosphorIconNames.ToKebabCase(known) : shape.Icon;
        IconWeight weight = Enum.IsDefined(shape.Weight) ? shape.Weight : IconWeight.Regular;

        return icon == shape.Icon && weight == shape.Weight ? shape : shape with { Icon = icon, Weight = weight };
    }

    // A hand-edited file may hold nulls or undefined values; only a class can be abstract. The font
    // follows the geometric shapes' rules.
    private static UmlClassifierShape NormalizeClassifier(UmlClassifierShape shape)
    {
        UmlClassifierKind kind = Enum.IsDefined(shape.Kind) ? shape.Kind : UmlClassifierKind.Class;
        bool isAbstract = shape.IsAbstract && kind == UmlClassifierKind.Class;
        string name = NormalizeText(shape.Name);
        ImmutableList<UmlMember> attributes = NormalizeMembers(shape.Attributes);
        ImmutableList<UmlMember> operations = NormalizeMembers(shape.Operations);
        ImmutableList<string> literals = shape.Literals is null ? []
            : shape.Literals.Exists(literal => literal is null || literal.Contains('\r')) ? [.. shape.Literals.Where(literal => literal is not null).Select(NormalizeText)]
            : shape.Literals;
        double fontSize = double.IsFinite(shape.FontSize)
            ? Math.Clamp(shape.FontSize, GeometricShape.MinFontSize, GeometricShape.MaxFontSize)
            : UmlClassifierShape.DefaultFontSize;
        string? family = string.IsNullOrWhiteSpace(shape.FontFamily) ? null : shape.FontFamily.Trim();

        return kind == shape.Kind && isAbstract == shape.IsAbstract && ReferenceEquals(name, shape.Name)
            && ReferenceEquals(attributes, shape.Attributes) && ReferenceEquals(operations, shape.Operations) && ReferenceEquals(literals, shape.Literals)
            && fontSize == shape.FontSize && family == shape.FontFamily
                ? shape
                : shape with
                {
                    Kind = kind,
                    IsAbstract = isAbstract,
                    Name = name,
                    Attributes = attributes,
                    Operations = operations,
                    Literals = literals,
                    FontSize = fontSize,
                    FontFamily = family,
                };
    }

    private static ImmutableList<UmlMember> NormalizeMembers(ImmutableList<UmlMember>? members)
    {
        if (members is null)
        {
            return [];
        }

        ImmutableList<UmlMember>.Builder result = ImmutableList.CreateBuilder<UmlMember>();
        bool changed = false;

        foreach (UmlMember? member in members)
        {
            if (member is null)
            {
                changed = true;
                continue;
            }

            string signature = NormalizeText(member.Signature);
            UmlMember normalized = !ReferenceEquals(signature, member.Signature) || !Enum.IsDefined(member.Visibility)
                ? member with
                {
                    Signature = signature,
                    Visibility = Enum.IsDefined(member.Visibility) ? member.Visibility : UmlVisibility.None,
                }
                : member;
            changed |= !ReferenceEquals(normalized, member);
            result.Add(normalized);
        }

        return changed ? result.ToImmutable() : members;
    }

    private static Connector? NormalizeConnector(Connector connector, HashSet<string> shapeIds)
    {
        ConnectorEnd? source = NormalizeEnd(connector.Source, shapeIds);
        ConnectorEnd? target = NormalizeEnd(connector.Target, shapeIds);

        if (source is null || target is null || (source.ShapeId is not null && source.ShapeId == target.ShapeId))
        {
            return null;
        }

        string label = NormalizeText(connector.Label);
        string sourceLabel = NormalizeText(connector.SourceLabel);
        string targetLabel = NormalizeText(connector.TargetLabel);

        return ReferenceEquals(source, connector.Source) && ReferenceEquals(target, connector.Target)
            && ReferenceEquals(label, connector.Label) && ReferenceEquals(sourceLabel, connector.SourceLabel) && ReferenceEquals(targetLabel, connector.TargetLabel)
            ? connector
            : connector with
            {
                Source = source,
                Target = target,
                Label = label,
                SourceLabel = sourceLabel,
                TargetLabel = targetLabel,
            };
    }

    // Lines are split at line feeds only: a carriage return would be measured and drawn. The same
    // instance when nothing changes.
    private static string NormalizeText(string? text)
        => text is null ? string.Empty
            : text.Contains('\r') ? text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n')
            : text;

    private static ConnectorEnd? NormalizeEnd(ConnectorEnd? end, HashSet<string> shapeIds)
    {
        if (end is null)
        {
            return null;
        }

        if (end.ShapeId is not null && shapeIds.Contains(end.ShapeId))
        {
            double? position = NormalizePosition(end);

            return position == end.Position ? end : end with { Position = position };
        }

        if (end.Point is { } point && double.IsFinite(point.X) && double.IsFinite(point.Y))
        {
            Point2D within = new(Math.Clamp(point.X, -MaxCoordinate, MaxCoordinate), Math.Clamp(point.Y, -MaxCoordinate, MaxCoordinate));

            return end.ShapeId is null && end.Position is null && within == point
                ? end
                : end with { ShapeId = null, Position = null, Point = within };
        }

        return null;
    }

    // A position along a fixed side, from 0 to 1; none on an automatic side or when it is not a number.
    private static double? NormalizePosition(ConnectorEnd end)
        => end.Side != AnchorSide.Auto && end.Position is { } position && double.IsFinite(position)
            ? Math.Clamp(position, 0, 1)
            : null;
}
