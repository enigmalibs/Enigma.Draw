using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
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
    /// shape but holding a finite point becomes free; null labels become empty.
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
            _ => result,
        };
    }

    private static GeometricShape NormalizeGeometric(GeometricShape shape)
    {
        double radius = double.IsFinite(shape.CornerRadius)
            ? Math.Clamp(shape.CornerRadius, 0, Math.Min(shape.Width, shape.Height) / 2)
            : 0;

        return radius != shape.CornerRadius || shape.Text is null
            ? shape with { CornerRadius = radius, Text = shape.Text ?? string.Empty }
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

    private static Connector? NormalizeConnector(Connector connector, HashSet<string> shapeIds)
    {
        ConnectorEnd? source = NormalizeEnd(connector.Source, shapeIds);
        ConnectorEnd? target = NormalizeEnd(connector.Target, shapeIds);

        if (source is null || target is null || (source.ShapeId is not null && source.ShapeId == target.ShapeId))
        {
            return null;
        }

        bool labelsNull = connector.Label is null || connector.SourceLabel is null || connector.TargetLabel is null;

        return ReferenceEquals(source, connector.Source) && ReferenceEquals(target, connector.Target) && !labelsNull
            ? connector
            : connector with
            {
                Source = source,
                Target = target,
                Label = connector.Label ?? string.Empty,
                SourceLabel = connector.SourceLabel ?? string.Empty,
                TargetLabel = connector.TargetLabel ?? string.Empty,
            };
    }

    private static ConnectorEnd? NormalizeEnd(ConnectorEnd? end, HashSet<string> shapeIds)
    {
        if (end is null)
        {
            return null;
        }

        if (end.ShapeId is not null && shapeIds.Contains(end.ShapeId))
        {
            return end;
        }

        if (end.Point is { } point && double.IsFinite(point.X) && double.IsFinite(point.Y))
        {
            return end.ShapeId is null ? end : end with { ShapeId = null };
        }

        return null;
    }
}
