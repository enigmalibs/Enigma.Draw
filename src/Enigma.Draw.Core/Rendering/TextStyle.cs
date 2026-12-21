namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// How a run of text is set.
/// </summary>
/// <param name="FontSize">The size, in world units.</param>
/// <param name="Bold">Whether it is bold.</param>
/// <param name="Italic">Whether it is italic.</param>
/// <param name="Underline">Whether it is underlined.</param>
/// <param name="FontFamily">The font family's name; <see langword="null"/> for the default font.</param>
public readonly record struct TextStyle(double FontSize, bool Bold = false, bool Italic = false, bool Underline = false, string? FontFamily = null);

/// <summary>
/// The measured size of one line of text.
/// </summary>
/// <param name="Width">The advance width.</param>
/// <param name="Height">The line box's height.</param>
/// <param name="Baseline">The baseline's distance from the top of the line box.</param>
public readonly record struct TextMetrics(double Width, double Height, double Baseline);

/// <summary>
/// One positioned line of text.
/// </summary>
/// <param name="Text">The text.</param>
/// <param name="Origin">The top-left corner of the line box.</param>
/// <param name="Baseline">The baseline's distance from <paramref name="Origin"/>.</param>
public readonly record struct TextLine(string Text, Geometry.Point2D Origin, double Baseline);
