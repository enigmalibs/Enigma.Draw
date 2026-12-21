using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;

namespace Enigma.Draw.Core.Editing;

/// <summary>
/// The group a palette entry is listed under.
/// </summary>
public enum ShapeCategory
{
    /// <summary>The basic shapes.</summary>
    Standard,

    /// <summary>The flowchart symbols, ordinary shapes under their flowchart names.</summary>
    Flowchart,

    /// <summary>UML class diagram elements.</summary>
    Uml,
}

/// <summary>
/// One entry of the shape palette.
/// </summary>
/// <param name="Key">The stable key, e.g. <c>flow-decision</c>.</param>
/// <param name="Category">The group it is listed under.</param>
/// <param name="DisplayName">What the palette calls it.</param>
/// <param name="Prototype">The shape it adds, with an empty id at (0, 0).</param>
public sealed record ShapeTemplate(string Key, ShapeCategory Category, string DisplayName, Shape Prototype);

/// <summary>
/// The shapes the palette offers.
/// </summary>
public static class ShapeCatalog
{
    /// <summary>
    /// Gets every entry, in palette order.
    /// </summary>
    public static IReadOnlyList<ShapeTemplate> All { get; } =
    [
        Geometric("rectangle", ShapeCategory.Standard, "Rectangle", ShapeKind.Rectangle, 120, 60),
        Geometric("rounded-rectangle", ShapeCategory.Standard, "Rounded rectangle", ShapeKind.Rectangle, 120, 60, cornerRadius: 12),
        Geometric("ellipse", ShapeCategory.Standard, "Ellipse", ShapeKind.Ellipse, 120, 80),
        Geometric("circle", ShapeCategory.Standard, "Circle", ShapeKind.Ellipse, 80, 80),
        Geometric("diamond", ShapeCategory.Standard, "Diamond", ShapeKind.Diamond, 100, 80),
        Geometric("triangle", ShapeCategory.Standard, "Triangle", ShapeKind.Triangle, 90, 80),
        Geometric("hexagon", ShapeCategory.Standard, "Hexagon", ShapeKind.Hexagon, 120, 70),
        Geometric("cylinder", ShapeCategory.Standard, "Cylinder", ShapeKind.Cylinder, 80, 100),
        Geometric("text", ShapeCategory.Standard, "Text", ShapeKind.Text, 100, 30, text: "Text"),
        Geometric("flow-process", ShapeCategory.Flowchart, "Process", ShapeKind.Rectangle, 120, 60),
        Geometric("flow-terminator", ShapeCategory.Flowchart, "Start / End", ShapeKind.Terminator, 120, 50),
        Geometric("flow-decision", ShapeCategory.Flowchart, "Decision", ShapeKind.Diamond, 120, 80),
        Geometric("flow-data", ShapeCategory.Flowchart, "Input / Output", ShapeKind.Parallelogram, 120, 60),
        Geometric("flow-document", ShapeCategory.Flowchart, "Document", ShapeKind.Document, 120, 70),
        Geometric("flow-predefined", ShapeCategory.Flowchart, "Predefined process", ShapeKind.PredefinedProcess, 120, 60),
        Geometric("flow-database", ShapeCategory.Flowchart, "Database", ShapeKind.Cylinder, 80, 100),
        Geometric("flow-preparation", ShapeCategory.Flowchart, "Preparation", ShapeKind.Hexagon, 120, 60),
        Geometric("flow-manual", ShapeCategory.Flowchart, "Manual operation", ShapeKind.Trapezoid, 120, 60),
        Geometric("flow-connector", ShapeCategory.Flowchart, "Connector", ShapeKind.Ellipse, 40, 40),
        Classifier("uml-class", "Class", new UmlClassifierShape { Id = string.Empty, Name = "ClassName" }),
        Classifier("uml-abstract-class", "Abstract class", new UmlClassifierShape { Id = string.Empty, IsAbstract = true, Name = "AbstractClass" }),
        Classifier("uml-interface", "Interface", new UmlClassifierShape { Id = string.Empty, Kind = UmlClassifierKind.Interface, Name = "InterfaceName" }),
        Classifier("uml-enumeration", "Enumeration", new UmlClassifierShape { Id = string.Empty, Kind = UmlClassifierKind.Enumeration, Name = "EnumName" }),
        Geometric("uml-note", ShapeCategory.Uml, "Note", ShapeKind.Note, 140, 80),
    ];

    /// <summary>
    /// The entries of one category, in palette order.
    /// </summary>
    /// <param name="category">The category.</param>
    /// <returns>Its entries.</returns>
    public static IReadOnlyList<ShapeTemplate> ByCategory(ShapeCategory category) => [.. All.Where(template => template.Category == category)];

    /// <summary>
    /// The entry with a key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The entry, or <see langword="null"/> when there is none.</returns>
    public static ShapeTemplate? Find(string key) => All.FirstOrDefault(template => template.Key == key);

    /// <summary>
    /// A new shape from an entry, centred on a world point.
    /// </summary>
    /// <param name="template">The entry.</param>
    /// <param name="center">Where its centre goes.</param>
    /// <param name="id">Its id.</param>
    /// <returns>The shape, its position rounded to two decimals.</returns>
    public static Shape Create(ShapeTemplate template, Point2D center, string id)
    {
        ArgumentNullException.ThrowIfNull(template);
        ArgumentException.ThrowIfNullOrEmpty(id);

        Shape prototype = template.Prototype;

        return prototype with
        {
            Id = id,
            X = GeometryRounding.Round(center.X - (prototype.Width / 2)),
            Y = GeometryRounding.Round(center.Y - (prototype.Height / 2)),
        };
    }

    // 160 wide, as tall as its empty compartments: the editor sizes it again with the real font.
    private static ShapeTemplate Classifier(string key, string name, UmlClassifierShape prototype)
        => new(key, ShapeCategory.Uml, name, UmlClassifierLayout.Normalize(prototype with { Width = 160 }, ApproximateTextMeasurer.Instance));

    private static ShapeTemplate Geometric(
        string key,
        ShapeCategory category,
        string name,
        ShapeKind kind,
        double width,
        double height,
        double cornerRadius = 0,
        string text = "")
        => new(key, category, name, new GeometricShape
        {
            Id = string.Empty,
            Kind = kind,
            Width = width,
            Height = height,
            CornerRadius = cornerRadius,
            Text = text,
        });
}
