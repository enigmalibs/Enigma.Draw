using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// A store that fails the way it is told to.
/// </summary>
internal sealed class FakeDiagramStore : IDiagramStore
{
    public Exception? LoadFailure { get; set; }

    public Exception? SaveFailure { get; set; }

    public DiagramDocument Loaded { get; set; } = DiagramDocument.Empty;

    /// <summary>
    /// What a save waits for before it ends: nothing, unless a test wants to act while one is under way.
    /// </summary>
    public Task SaveGate { get; set; } = Task.CompletedTask;

    /// <summary>
    /// The document of each save, in order.
    /// </summary>
    public List<DiagramDocument> Saved { get; } = [];

    public Task<DiagramDocument> LoadAsync(string path, CancellationToken cancellationToken = default)
        => LoadFailure is { } failure ? Task.FromException<DiagramDocument>(failure) : Task.FromResult(Loaded);

    public Task SaveAsync(string path, DiagramDocument document, CancellationToken cancellationToken = default)
    {
        Saved.Add(document);

        return SaveFailure is { } failure ? Task.FromException(failure) : SaveGate;
    }
}
