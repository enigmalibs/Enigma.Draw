using System.Threading;
using System.Threading.Tasks;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Reads and writes diagram files.
/// </summary>
public interface IDiagramStore
{
    /// <summary>
    /// Reads a diagram file.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The document, normalized.</returns>
    /// <exception cref="DiagramFormatException">The file is not a diagram this version can read.</exception>
    /// <exception cref="System.IO.IOException">The file could not be read.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The file may not be read.</exception>
    Task<DiagramDocument> LoadAsync(string path, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a diagram file atomically: a crash or a full disk never leaves a truncated file.
    /// </summary>
    /// <param name="path">The file.</param>
    /// <param name="document">The document.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes once the file is in place.</returns>
    /// <exception cref="System.IO.IOException">The file could not be written.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The file may not be written.</exception>
    Task SaveAsync(string path, DiagramDocument document, CancellationToken cancellationToken = default);
}
