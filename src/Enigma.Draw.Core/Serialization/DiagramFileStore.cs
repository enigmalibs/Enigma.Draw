using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Draw.Core.Files;
using Enigma.Draw.Core.Model;

namespace Enigma.Draw.Core.Serialization;

/// <summary>
/// Reads and writes diagram files on disk, as UTF-8 JSON.
/// </summary>
public sealed class DiagramFileStore : IDiagramStore
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: false);

    private readonly long _maximumBytes;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiagramFileStore"/> class.
    /// </summary>
    /// <param name="maximumBytes">The largest file read.</param>
    public DiagramFileStore(long maximumBytes = DiagramFileType.MaximumBytes)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maximumBytes);

        _maximumBytes = maximumBytes;
    }

    /// <inheritdoc />
    public async Task<DiagramDocument> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string json;

        await using (FileStream stream = new(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true))
        {
            if (stream.Length > _maximumBytes)
            {
                throw new DiagramFormatException(
                    DiagramFormatError.TooLarge,
                    $"The file is larger than {_maximumBytes / (1024 * 1024)} MiB.");
            }

            using StreamReader reader = new(stream, Utf8WithoutBom, detectEncodingFromByteOrderMarks: true);
            json = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
        }

        return DiagramSerializer.Deserialize(json);
    }

    /// <inheritdoc />
    public async Task SaveAsync(string path, DiagramDocument document, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(document);

        byte[] bytes = Utf8WithoutBom.GetBytes(DiagramSerializer.Serialize(document));

        await AtomicFile.WriteAsync(path, (stream, token) => stream.WriteAsync(bytes, token).AsTask(), cancellationToken).ConfigureAwait(false);
    }
}
