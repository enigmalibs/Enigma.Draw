using System;
using System.IO;
using Enigma.Configuration;
using Enigma.Draw.Core;
using Enigma.Draw.Core.Serialization;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Words a failure for the user. The message of an exception is written for developers: it goes to the
/// log, and what has no wording here says where the log is.
/// </summary>
public sealed class FailureText
{
    private readonly string _logFilePath;

    /// <summary>
    /// Initializes a new instance of the <see cref="FailureText"/> class.
    /// </summary>
    /// <param name="logFilePath">Where the log is written.</param>
    public FailureText(string logFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);

        _logFilePath = logFilePath;
    }

    /// <summary>
    /// Gets what to say about an error nothing expected.
    /// </summary>
    public string Unexpected => $"You can go on working and save your diagrams. {Details}";

    private string Details => $"The details are in the log: {_logFilePath}";

    /// <summary>
    /// Says why a file could not be read or written.
    /// </summary>
    /// <param name="exception">The failure.</param>
    /// <returns>One or two sentences.</returns>
    public string ReasonFor(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        return exception switch
        {
            DiagramFormatException { Error: DiagramFormatError.NotADiagram } => $"The file is not an {AppInfo.DisplayName} diagram.",
            DiagramFormatException { Error: DiagramFormatError.NewerVersion } => $"It was saved by a newer version of {AppInfo.DisplayName}. Update the application to open it.",
            DiagramFormatException { Error: DiagramFormatError.TooLarge } => "The file is too large to be a diagram.",
            DiagramFormatException => "The file is damaged or is not a valid diagram.",
            FileNotFoundException => "File not found.",
            DirectoryNotFoundException => "The folder does not exist.",
            PathTooLongException => "The name of the file or of its folder is too long.",
            UnauthorizedAccessException => "You do not have permission to access this file.",
            IOException when IsDiskFull(exception.HResult) => "There is not enough space on the disk.",
            IOException when IsInUse(exception.HResult) => "Another application is using the file.",
            EnigmaConfigurationException { InnerException: { } inner } => ReasonFor(inner),
            _ => $"The file could not be read or written. {Details}",
        };
    }

    // ERROR_DISK_FULL and ERROR_HANDLE_DISK_FULL on Windows; elsewhere the error number itself: ENOSPC,
    // and EDQUOT on Linux and macOS.
    private static bool IsDiskFull(int code) => code is unchecked((int)0x80070070) or unchecked((int)0x80070027) or 28 or 122 or 69;

    // ERROR_SHARING_VIOLATION and ERROR_LOCK_VIOLATION on Windows; EWOULDBLOCK on Linux and macOS.
    private static bool IsInUse(int code) => code is unchecked((int)0x80070020) or unchecked((int)0x80070021) or 11 or 35;
}
