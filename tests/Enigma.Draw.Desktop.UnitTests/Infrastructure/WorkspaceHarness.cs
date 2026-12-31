using System;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// A workspace over real files in a temporary folder, with the prompts faked.
/// </summary>
internal sealed class WorkspaceHarness : IDisposable
{
    public WorkspaceHarness()
    {
        Files = new DocumentFiles(Store, new FileFailures(Messages, new FailureText("/logs/app.log"), NullLogger<FileFailures>.Instance), Status);
        Workspace = new WorkspaceViewModel(Files, new DiagramSessionFactory(ApproximateTextMeasurer.Instance), Prompts, Unsaved, Active);
    }

    public TempFolder Folder { get; } = new();

    public DiagramFileStore Store { get; } = new();

    public FakeMessageService Messages { get; } = new();

    public StatusMessages Status { get; } = new();

    public FakeFilePrompts Prompts { get; } = new();

    public FakeUnsavedChangesPrompt Unsaved { get; } = new();

    public ActiveSession Active { get; } = new();

    public DocumentFiles Files { get; }

    public WorkspaceViewModel Workspace { get; }

    public void Dispose() => Folder.Dispose();
}
