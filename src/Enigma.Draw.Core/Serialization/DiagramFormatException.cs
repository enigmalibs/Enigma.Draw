using System;

namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Thrown when a file or a text cannot be read as a diagram.
/// </summary>
public sealed class DiagramFormatException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramFormatException"/> class.
    /// </summary>
    /// <param name="error">Why the content was refused.</param>
    /// <param name="message">The message.</param>
    /// <param name="inner">The underlying exception, if any.</param>
    public DiagramFormatException(DiagramFormatError error, string message, Exception? inner = null)
        : base(message, inner)
        => Error = error;

    /// <summary>
    /// Gets why the content was refused.
    /// </summary>
    public DiagramFormatError Error { get; }
}
