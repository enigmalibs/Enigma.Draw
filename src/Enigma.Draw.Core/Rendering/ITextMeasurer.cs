namespace Enigma.Draw.Core.Rendering;

/// <summary>
/// Measures single lines of text, so layout is computed once for every output.
/// </summary>
public interface ITextMeasurer
{
    /// <summary>
    /// Measures one line.
    /// </summary>
    /// <param name="text">The line, without line breaks.</param>
    /// <param name="style">How it is set.</param>
    /// <returns>Its metrics.</returns>
    TextMetrics Measure(string text, TextStyle style);
}
