using System;
using System.IO;
using System.Runtime.InteropServices;
using Enigma.Draw.Core;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Leaves a trace of a start that failed. The application's log is not used: it may be what failed, or
/// not be there yet.
/// </summary>
internal static class StartupErrorLog
{
    /// <summary>
    /// Writes a failure, in place of the previous one.
    /// </summary>
    /// <param name="locate">
    /// Gives the file. Called here because it can fail too — without a folder for the user's files — and
    /// must not hide the failure to write.
    /// </param>
    /// <param name="exception">The failure.</param>
    /// <returns><see langword="false"/> when it could not be written; the failure itself matters more.</returns>
    public static bool TryWrite(Func<string> locate, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(locate);
        ArgumentNullException.ThrowIfNull(exception);

        try
        {
            string path = Path.GetFullPath(locate());
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(
                path,
                $"{DateTimeOffset.Now:O}\n{AppInfo.DisplayName} {AppInfo.Version} could not start or ended on an error.\n"
                + $"{RuntimeInformation.OSDescription}, {RuntimeInformation.FrameworkDescription}\n\n{exception}\n");

            return true;
        }
        catch (Exception failure) when (failure is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return false;
        }
    }
}
