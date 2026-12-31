using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// The handles of the selected shape, and the gestures they start: resizing and rotating it.
/// </summary>
/// <remarks>
/// <see cref="InteractionController"/> decides which gesture a press starts, and when it ends.
/// </remarks>
internal sealed class ShapeHandleGestures
{
    private readonly DiagramSession _session;
    private HandleKind _handle;
    private Shape? _shape;
    private Point2D _grabOffset;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShapeHandleGestures"/> class.
    /// </summary>
    /// <param name="session">The session whose shape it changes.</param>
    public ShapeHandleGestures(DiagramSession session)
        => _session = session ?? throw new ArgumentNullException(nameof(session));

    /// <summary>
    /// Gets the shape whose handles show: the only element selected, a shape, not pinned.
    /// </summary>
    public Shape? Target
        => Editor.Selection.Count == 1 && Editor.SelectedShapes is [{ Pinned: false } shape] ? shape : null;

    /// <summary>
    /// Gets the handles to draw, with a "+" per member compartment for a classifier.
    /// </summary>
    public IReadOnlyList<HandlePosition> Handles
        => Target is { } shape ? [.. SelectionHandles.For(shape, Viewport), .. AddHandles(shape)] : [];

    private DiagramEditor Editor => _session.Editor;

    private Viewport Viewport => _session.Viewport;

    /// <summary>
    /// The pointer shown over a handle.
    /// </summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The pointer.</returns>
    public static CursorKind CursorFor(HandleKind handle) => handle switch
    {
        HandleKind.AddAttribute or HandleKind.AddOperation or HandleKind.AddLiteral => CursorKind.Hand,
        HandleKind.TopLeft or HandleKind.BottomRight => CursorKind.SizeNWSE,
        HandleKind.TopRight or HandleKind.BottomLeft => CursorKind.SizeNESW,
        HandleKind.Left or HandleKind.Right => CursorKind.SizeWE,
        HandleKind.Top or HandleKind.Bottom => CursorKind.SizeNS,
        _ => CursorKind.Cross,
    };

    /// <summary>
    /// What a "+" handle adds.
    /// </summary>
    /// <param name="handle">The handle.</param>
    /// <returns>The kind of row, or <see langword="null"/> for a handle that resizes or rotates.</returns>
    public static TextEditPart? AddedBy(HandleKind handle) => handle switch
    {
        HandleKind.AddAttribute => TextEditPart.UmlAttribute,
        HandleKind.AddOperation => TextEditPart.UmlOperation,
        HandleKind.AddLiteral => TextEditPart.UmlLiteral,
        _ => null,
    };

    /// <summary>
    /// Starts dragging a handle.
    /// </summary>
    /// <param name="shape">The shape it belongs to.</param>
    /// <param name="handle">The handle.</param>
    /// <param name="pressScreen">Where the button was pressed.</param>
    public void Start(Shape shape, HandleKind handle, Point2D pressScreen)
    {
        _handle = handle;
        _shape = shape;

        // The pointer rarely lands on the handle's exact centre: the handle keeps that offset.
        Point2D handleScreen = SelectionHandles.For(shape, Viewport).First(position => position.Kind == handle).Screen;
        _grabOffset = Viewport.ToWorld(handleScreen) - Viewport.ToWorld(pressScreen);
    }

    /// <summary>
    /// Shows the shape as the pointer resizes or rotates it.
    /// </summary>
    /// <param name="input">The pointer.</param>
    public void Drag(PointerInput input)
    {
        if (_shape is not { } shape)
        {
            return;
        }

        Point2D world = Viewport.ToWorld(input.Screen) + _grabOffset;
        Shape changed;

        if (_handle == HandleKind.Rotate)
        {
            changed = shape with { Rotation = RotateMath.Snap(RotateMath.AngleTo(shape.Center, world), input.Modifiers) };
        }
        else
        {
            bool keepAspect = input.Modifiers.HasFlag(InputModifiers.Shift)
                || ShapeCapabilities.GetResizeMode(shape) == ResizeMode.Uniform;
            Size2D? minimum = shape is UmlClassifierShape classifier ? UmlClassifierLayout.Compute(classifier, _session.Measurer).MinSize : null;
            Rect2D bounds = ResizeMath.Resize(shape, _handle, world, keepAspect, minimum);
            changed = shape with { X = bounds.X, Y = bounds.Y, Width = bounds.Width, Height = bounds.Height };
        }

        Editor.Preview(document => DocumentEdits.ReplaceShape(document, changed));
    }

    /// <summary>
    /// Ends the gesture.
    /// </summary>
    public void End() => _shape = null;

    // One "+" per member compartment, just right of the right edge, turned with the shape.
    private IEnumerable<HandlePosition> AddHandles(Shape shape)
    {
        if (shape is not UmlClassifierShape classifier)
        {
            yield break;
        }

        Matrix2D toWorld = ShapeBounds.LocalToWorld(classifier);
        Point2D right = toWorld.TransformVector(new Point2D(1, 0)).Normalized();

        foreach (UmlCompartment compartment in UmlClassifierLayout.Compute(classifier, _session.Measurer).Compartments)
        {
            HandleKind? kind = compartment.Part switch
            {
                UmlPart.Attribute => HandleKind.AddAttribute,
                UmlPart.Operation => HandleKind.AddOperation,
                UmlPart.Literal => HandleKind.AddLiteral,
                _ => null,
            };

            if (kind is { } add)
            {
                Point2D edge = Viewport.ToScreen(toWorld.Transform(new Point2D(classifier.Width, compartment.Bounds.Center.Y)));
                yield return new HandlePosition(add, edge + (right * InteractionController.AddHandleOffset));
            }
        }
    }
}
