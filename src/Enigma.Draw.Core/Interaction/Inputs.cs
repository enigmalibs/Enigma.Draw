using System;
using Enigma.Draw.Core.Geometry;

namespace Enigma.Draw.Core.Interaction;

/// <summary>
/// A pointer button.
/// </summary>
public enum PointerButton
{
    /// <summary>No button: a move.</summary>
    None,

    /// <summary>The primary button.</summary>
    Left,

    /// <summary>The wheel button.</summary>
    Middle,

    /// <summary>The secondary button.</summary>
    Right,
}

/// <summary>
/// The modifier keys held during an input.
/// </summary>
[Flags]
public enum InputModifiers
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>Shift.</summary>
    Shift = 1,

    /// <summary>Control (Command on macOS).</summary>
    Control = 2,

    /// <summary>Alt (Option on macOS).</summary>
    Alt = 4,
}

/// <summary>
/// One pointer event, in the canvas's screen coordinates.
/// </summary>
/// <param name="Screen">Where, relative to the canvas.</param>
/// <param name="Button">The button pressed or released; <see cref="PointerButton.None"/> for a move.</param>
/// <param name="Modifiers">The modifier keys held.</param>
/// <param name="ClickCount">1 for a click, 2 for a double-click.</param>
public readonly record struct PointerInput(Point2D Screen, PointerButton Button = PointerButton.None, InputModifiers Modifiers = InputModifiers.None, int ClickCount = 1);

/// <summary>
/// The direction of an arrow key.
/// </summary>
public enum NudgeDirection
{
    /// <summary>Left.</summary>
    Left,

    /// <summary>Up.</summary>
    Up,

    /// <summary>Right.</summary>
    Right,

    /// <summary>Down.</summary>
    Down,
}

/// <summary>
/// The pointer shape the canvas should show.
/// </summary>
public enum CursorKind
{
    /// <summary>The ordinary arrow.</summary>
    Arrow,

    /// <summary>Four arrows: what is under the pointer can be dragged.</summary>
    Move,

    /// <summary>A hand: the view pans.</summary>
    Hand,

    /// <summary>A cross.</summary>
    Cross,

    /// <summary>Resizes horizontally.</summary>
    SizeWE,

    /// <summary>Resizes vertically.</summary>
    SizeNS,

    /// <summary>Resizes along the top-left to bottom-right diagonal.</summary>
    SizeNWSE,

    /// <summary>Resizes along the top-right to bottom-left diagonal.</summary>
    SizeNESW,
}
