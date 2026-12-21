using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Rendering;

namespace Enigma.Draw.Desktop.Controls;

/// <summary>
/// A sample of a connector kind, drawn left to right across the control, for the palette, the
/// inspector and the menus — in the preview colours, with lines as wide as a shape thumbnail's.
/// </summary>
public sealed class ConnectorThumbnail : Control
{
    /// <summary>Defines the <see cref="Kind"/> property.</summary>
    public static readonly StyledProperty<ConnectorKind> KindProperty =
        AvaloniaProperty.Register<ConnectorThumbnail, ConnectorKind>(nameof(Kind), ConnectorKind.Arrow);

    /// <summary>Defines the <see cref="Routing"/> property.</summary>
    public static readonly StyledProperty<ConnectorRouting> RoutingProperty =
        AvaloniaProperty.Register<ConnectorThumbnail, ConnectorRouting>(nameof(Routing));

    /// <summary>The space kept clear on the left and right, in pixels.</summary>
    public const double Padding = 3;

    // The sample is drawn this long in world units, then scaled to the control, so its ends keep
    // their proportions to the line.
    private const double SampleLength = 48;

    static ConnectorThumbnail() => AffectsRender<ConnectorThumbnail>(KindProperty, RoutingProperty);

    /// <summary>
    /// Initializes a new instance of the <see cref="ConnectorThumbnail"/> class.
    /// </summary>
    public ConnectorThumbnail() => ActualThemeVariantChanged += (_, _) => InvalidateVisual();

    /// <summary>
    /// Gets or sets the kind drawn.
    /// </summary>
    public ConnectorKind Kind
    {
        get => GetValue(KindProperty);
        set => SetValue(KindProperty, value);
    }

    /// <summary>
    /// Gets or sets the routing of the sample.
    /// </summary>
    public ConnectorRouting Routing
    {
        get => GetValue(RoutingProperty);
        set => SetValue(RoutingProperty, value);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        double width = Bounds.Width - (2 * Padding);

        if (width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        Connector sample = new()
        {
            Id = "sample",
            Kind = Kind,
            Routing = Routing,
            Source = ConnectorEnd.Free(new Point2D(0, 0)),
            Target = ConnectorEnd.Free(new Point2D(SampleLength, 0)),
        };
        double scale = width / SampleLength;

        AvaloniaDrawingSurface surface = new(context);
        surface.PushTransform(Matrix2D.CreateScale(scale, scale) * Matrix2D.CreateTranslation(Padding, Bounds.Height / 2));
        ShapeThumbnail.RendererFor(scale).RenderConnector(sample, DiagramDocument.Empty, surface, DiagramThemes.From(ActualThemeVariant).ForIcons());
        surface.PopTransform();
    }
}
