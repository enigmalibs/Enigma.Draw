using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

internal sealed class FakeFilePrompts : IFilePrompts
{
    public Queue<IReadOnlyList<string>> FilesToOpen { get; } = new();

    public Queue<string?> SavePaths { get; } = new();

    public int OpenQuestions { get; private set; }

    public int SaveQuestions { get; private set; }

    public string? LastSuggestedName { get; private set; }

    public Task<IReadOnlyList<string>> AskDiagramsToOpenAsync()
    {
        OpenQuestions++;

        return Task.FromResult(FilesToOpen.Count > 0 ? FilesToOpen.Dequeue() : (IReadOnlyList<string>)[]);
    }

    public Queue<string?> ExportPaths { get; } = new();

    public (string Name, string Extension, string Type)? LastExport { get; private set; }

    public Task<string?> AskWhereToExportAsync(string suggestedName, string extension, string typeDisplayName)
    {
        LastExport = (suggestedName, extension, typeDisplayName);

        return Task.FromResult(ExportPaths.Count > 0 ? ExportPaths.Dequeue() : null);
    }

    public Task<string?> AskWhereToSaveAsync(string suggestedName)
    {
        SaveQuestions++;
        LastSuggestedName = suggestedName;

        return Task.FromResult(SavePaths.Count > 0 ? SavePaths.Dequeue() : null);
    }
}
