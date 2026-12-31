using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.Draw.Core.Files;

/// <summary>
/// Writes a file completely or not at all.
/// </summary>
public static class AtomicFile
{
    /// <summary>
    /// Writes a file under a temporary name beside it, and gives it its own name once it is complete: a
    /// failure on the way leaves what was there before.
    /// </summary>
    /// <remarks>
    /// Only the content of an existing file changes. A symbolic link stays one, and the file it leads to is
    /// written; on Unix the permissions are kept; a file that may not be written is refused, although its
    /// folder would allow replacing it.
    /// </remarks>
    /// <param name="path">The file.</param>
    /// <param name="write">Writes the content.</param>
    /// <param name="cancellationToken">Gives the write up.</param>
    /// <returns>A task that completes once the file is on the disk.</returns>
    /// <exception cref="IOException">The file could not be written.</exception>
    /// <exception cref="UnauthorizedAccessException">The file or its folder may not be written.</exception>
    public static async Task WriteAsync(string path, Func<Stream, CancellationToken, Task> write, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(write);

        string target = TargetOf(Path.GetFullPath(path));
        string directory = Path.GetDirectoryName(target) ?? throw new IOException($"'{path}' has no folder.");
        string temporary = Path.Combine(directory, $".{Path.GetFileName(target)}.{Guid.NewGuid():N}.tmp");
        UnixFileMode? mode = null;

        if (File.Exists(target))
        {
            RequireWritable(target);
            mode = OperatingSystem.IsWindows() ? null : File.GetUnixFileMode(target);
        }

        try
        {
            await using (FileStream stream = Create(temporary, mode))
            {
                await write(stream, cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, target, overwrite: true);
        }
        catch
        {
            TryDelete(temporary);
            throw;
        }
    }

    // Where a symbolic link leads, through every link on the way; the path itself when it is not a link.
    private static string TargetOf(string fullPath)
        => new FileInfo(fullPath).LinkTarget is null
            ? fullPath
            : File.ResolveLinkTarget(fullPath, returnFinalTarget: true)?.FullName ?? fullPath;

    // Replacing a file needs the permission to write its folder, not the file: opening it asks for the file's.
    private static void RequireWritable(string path)
    {
        using FileStream probe = new(path, FileMode.Open, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
    }

    private static FileStream Create(string path, UnixFileMode? mode)
    {
        FileStreamOptions options = new()
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = FileOptions.Asynchronous,
        };

        if (OperatingSystem.IsWindows() || mode is not { } kept)
        {
            return new FileStream(path, options);
        }

        // Private until it has the permissions of the file it replaces, which the process's mask could narrow.
        options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        FileStream stream = new(path, options);

        try
        {
            File.SetUnixFileMode(stream.SafeFileHandle, kept);
        }
        catch
        {
            stream.Dispose();
            throw;
        }

        return stream;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The original failure is the one worth reporting.
        }
    }
}
