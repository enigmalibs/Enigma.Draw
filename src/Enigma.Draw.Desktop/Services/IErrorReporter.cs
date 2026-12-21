using System;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Where an exception nobody handled ends up: logged, and shown to the user without ending the
/// application.
/// </summary>
public interface IErrorReporter
{
    /// <summary>
    /// Reports an exception.
    /// </summary>
    /// <param name="exception">What was thrown.</param>
    /// <param name="source">Where it was caught — <c>dispatcher</c>, <c>background</c>, …</param>
    void Report(Exception exception, string source);
}
