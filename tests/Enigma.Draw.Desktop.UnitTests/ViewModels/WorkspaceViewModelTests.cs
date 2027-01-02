using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

/// <summary>
/// The workspace's rules, over real files in a temporary folder.
/// </summary>
public sealed class WorkspaceViewModelTests
{
    private static readonly DiagramDocument OneShape = DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a" }] };

    private static async Task<string> WriteDiagramAsync(WorkspaceHarness harness, string name, DiagramDocument? document = null)
    {
        string path = harness.Folder.PathOf(name);
        await harness.Store.SaveAsync(path, document ?? OneShape, TestContext.Current.CancellationToken);

        return path;
    }

    private static void Edit(DocumentTabViewModel tab)
        => tab.Session.Editor.Apply(document => document with { Shapes = document.Shapes.Add(new GeometricShape { Id = Guid.NewGuid().ToString("N") }) });

    [Fact]
    public async Task APathAlreadyOpen_ActivatesItsTab()
    {
        using WorkspaceHarness harness = new();
        string a = await WriteDiagramAsync(harness, "a.edraw");
        string b = await WriteDiagramAsync(harness, "b.edraw");
        await harness.Workspace.OpenFilesAsync([a, b]);

        await harness.Workspace.OpenFilesAsync([a]);

        Assert.Equal(2, harness.Workspace.Tabs.Count);
        Assert.Equal(a, harness.Workspace.ActiveTab!.FilePath);
    }

    [Fact]
    public async Task WhatOpensShowsOrClosesATab_AsksForTheDiagrams_AndASaveDoesNot()
    {
        using WorkspaceHarness harness = new();
        WorkspaceViewModel workspace = harness.Workspace;
        string a = await WriteDiagramAsync(harness, "a.edraw");
        int asked = 0;
        workspace.DiagramsRequested += (_, _) => asked++;

        int Since()
        {
            int count = asked;
            asked = 0;
            return count;
        }

        await workspace.OpenFilesAsync([a]);
        Assert.Equal(1, Since());

        // Already open, and already the active tab.
        await workspace.OpenFilesAsync([a]);
        Assert.Equal(1, Since());

        workspace.NewCommand.Execute(null);
        Assert.Equal(1, Since());

        workspace.NextTabCommand.Execute(null);
        workspace.PreviousTabCommand.Execute(null);
        Assert.Equal(2, Since());

        // The picker is cancelled.
        await workspace.OpenCommand.ExecuteAsync(null);
        Assert.Equal(0, Since());

        workspace.ActiveTab = workspace.Tabs[0];
        await workspace.SaveCommand.ExecuteAsync(null);
        Assert.Equal(0, Since());

        await workspace.CloseTabCommand.ExecuteAsync(null);
        Assert.Equal(1, Since());
    }

    [Fact]
    public async Task AFailedLoad_OpensNoTab()
    {
        using WorkspaceHarness harness = new();
        string broken = harness.Folder.Write("broken.edraw", "{ nonsense");

        await harness.Workspace.OpenFilesAsync([broken]);

        Assert.Empty(harness.Workspace.Tabs);
        Assert.Equal("Could not open broken.edraw", Assert.Single(harness.Messages.Errors).Title);
    }

    [Fact]
    public async Task Start_OpensEveryExistingFileInOrder_AndReportsAMissingOne()
    {
        using WorkspaceHarness harness = new();
        string a = await WriteDiagramAsync(harness, "a.edraw");
        string b = await WriteDiagramAsync(harness, "b.edraw");
        string missing = harness.Folder.PathOf("missing.edraw");
        StartupFiles startup = StartupFiles.Parse([a, missing, b], harness.Folder.Root, File.Exists, Directory.Exists);

        await harness.Workspace.StartAsync(startup);

        Assert.Equal([a, b], harness.Workspace.Tabs.Select(tab => tab.FilePath));
        (string title, string message) = Assert.Single(harness.Messages.Errors);
        Assert.Equal("Could not open missing.edraw", title);
        Assert.Contains("File not found", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Start_WithNothingOpened_CreatesUntitled1()
    {
        using WorkspaceHarness harness = new();

        await harness.Workspace.StartAsync(StartupFiles.Parse([], harness.Folder.Root, File.Exists, Directory.Exists));

        Assert.Equal("Untitled-1", Assert.Single(harness.Workspace.Tabs).Title);
    }

    [Fact]
    public async Task SaveOnAnUntitledTab_IsSaveAs_AndSetsThePath()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        DocumentTabViewModel tab = harness.Workspace.ActiveTab!;
        Edit(tab);
        string target = harness.Folder.PathOf("saved.edraw");
        harness.Prompts.SavePaths.Enqueue(target);

        await harness.Workspace.SaveCommand.ExecuteAsync(null);

        Assert.Equal(1, harness.Prompts.SaveQuestions);
        Assert.Equal("Untitled-1.edraw", harness.Prompts.LastSuggestedName);
        Assert.Equal(target, tab.FilePath);
        Assert.False(tab.IsDirty);
        Assert.Single((await harness.Store.LoadAsync(target, TestContext.Current.CancellationToken)).Shapes);
    }

    [Fact]
    public async Task ACancelledPicker_ChangesNothing()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        DocumentTabViewModel tab = harness.Workspace.ActiveTab!;
        Edit(tab);

        await harness.Workspace.SaveAsCommand.ExecuteAsync(null);

        Assert.Null(tab.FilePath);
        Assert.True(tab.IsDirty);
    }

    [Fact]
    public async Task AFailedWrite_LeavesTheTabDirty_AndItsPathUnchanged()
    {
        using WorkspaceHarness harness = new();
        string a = await WriteDiagramAsync(harness, "a.edraw");
        await harness.Workspace.OpenFilesAsync([a]);
        DocumentTabViewModel tab = harness.Workspace.ActiveTab!;
        Edit(tab);
        harness.Prompts.SavePaths.Enqueue(Path.Combine(harness.Folder.Root, "no-such-folder", "b.edraw"));

        await harness.Workspace.SaveAsCommand.ExecuteAsync(null);

        Assert.Equal(a, tab.FilePath);
        Assert.True(tab.IsDirty);
        Assert.Single(harness.Messages.Errors);
    }

    [Fact]
    public async Task ASuccessfulSave_MarksTheDocumentSaved()
    {
        using WorkspaceHarness harness = new();
        string a = await WriteDiagramAsync(harness, "a.edraw");
        await harness.Workspace.OpenFilesAsync([a]);
        DocumentTabViewModel tab = harness.Workspace.ActiveTab!;
        Edit(tab);

        await harness.Workspace.SaveCommand.ExecuteAsync(null);

        Assert.False(tab.IsDirty);
        Assert.Equal(0, harness.Prompts.SaveQuestions);
        Assert.Equal(2, (await harness.Store.LoadAsync(a, TestContext.Current.CancellationToken)).Shapes.Count);
        Assert.Equal($"Saved {a}", harness.Status.Current);
    }

    [Theory]
    [InlineData(UnsavedChangesChoice.Cancel, true)]
    [InlineData(UnsavedChangesChoice.Discard, false)]
    public async Task ClosingADirtyTab_Asks_AndCancelKeepsIt(UnsavedChangesChoice answer, bool kept)
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        Edit(harness.Workspace.ActiveTab!);
        harness.Unsaved.Answers.Enqueue(answer);

        await harness.Workspace.CloseTabCommand.ExecuteAsync(null);

        Assert.Equal(["Untitled-1"], harness.Unsaved.AskedAbout);
        Assert.Equal(kept, harness.Workspace.Tabs.Count == 1);
    }

    [Fact]
    public async Task SaveThatIsCancelledOrFails_KeepsTheTab()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        Edit(harness.Workspace.ActiveTab!);
        harness.Unsaved.Answers.Enqueue(UnsavedChangesChoice.Save);
        harness.Unsaved.Answers.Enqueue(UnsavedChangesChoice.Save);
        harness.Prompts.SavePaths.Enqueue(null);
        harness.Prompts.SavePaths.Enqueue(Path.Combine(harness.Folder.Root, "no-such-folder", "b.edraw"));

        await harness.Workspace.CloseTabCommand.ExecuteAsync(null);
        await harness.Workspace.CloseTabCommand.ExecuteAsync(null);

        Assert.Single(harness.Workspace.Tabs);
    }

    [Fact]
    public async Task SaveThenClose_ClosesTheTab()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        Edit(harness.Workspace.ActiveTab!);
        harness.Unsaved.Answers.Enqueue(UnsavedChangesChoice.Save);
        harness.Prompts.SavePaths.Enqueue(harness.Folder.PathOf("kept.edraw"));

        await harness.Workspace.CloseTabCommand.ExecuteAsync(null);

        Assert.Empty(harness.Workspace.Tabs);
        Assert.True(File.Exists(harness.Folder.PathOf("kept.edraw")));
    }

    [Fact]
    public async Task Closing_ActivatesTheRightNeighbour_ElseTheLeft()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        harness.Workspace.NewCommand.Execute(null);
        harness.Workspace.NewCommand.Execute(null);
        DocumentTabViewModel[] tabs = [.. harness.Workspace.Tabs];

        await harness.Workspace.CloseTabCommand.ExecuteAsync(tabs[1]);
        Assert.Same(tabs[2], harness.Workspace.ActiveTab);

        await harness.Workspace.CloseTabCommand.ExecuteAsync(tabs[2]);
        Assert.Same(tabs[0], harness.Workspace.ActiveTab);

        await harness.Workspace.CloseTabCommand.ExecuteAsync(null);
        Assert.Null(harness.Workspace.ActiveTab);
        Assert.False(harness.Workspace.HasActiveTab);
    }

    [Fact]
    public async Task UntitledNumbers_CountUpForTheWindowsLife()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        await harness.Workspace.CloseTabCommand.ExecuteAsync(null);

        harness.Workspace.NewCommand.Execute(null);
        harness.Workspace.NewCommand.Execute(null);

        Assert.Equal(["Untitled-2", "Untitled-3"], harness.Workspace.Tabs.Select(tab => tab.Title));
    }

    [Fact]
    public async Task CloseAll_StopsAtTheFirstCancel()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        harness.Workspace.NewCommand.Execute(null);
        Edit(harness.Workspace.ActiveTab!);
        harness.Workspace.NewCommand.Execute(null);
        harness.Unsaved.Answers.Enqueue(UnsavedChangesChoice.Cancel);

        Assert.False(await harness.Workspace.TryCloseAllAsync());

        Assert.Equal(["Untitled-2", "Untitled-3"], harness.Workspace.Tabs.Select(tab => tab.Title));
        Assert.True(harness.Workspace.HasUnsavedChanges);
    }

    [Fact]
    public async Task OpenCommand_OpensWhatThePickerChose()
    {
        using WorkspaceHarness harness = new();
        string a = await WriteDiagramAsync(harness, "a.edraw");
        harness.Prompts.FilesToOpen.Enqueue([a]);

        await harness.Workspace.OpenCommand.ExecuteAsync(null);

        Assert.Equal(a, Assert.Single(harness.Workspace.Tabs).FilePath);
    }

    [Fact]
    public void NextAndPrevious_Cycle()
    {
        using WorkspaceHarness harness = new();
        harness.Workspace.NewCommand.Execute(null);
        harness.Workspace.NewCommand.Execute(null);

        harness.Workspace.NextTabCommand.Execute(null);
        Assert.Equal("Untitled-1", harness.Workspace.ActiveTab!.Title);

        harness.Workspace.PreviousTabCommand.Execute(null);
        Assert.Equal("Untitled-2", harness.Workspace.ActiveTab!.Title);
    }

    [Fact]
    public async Task SaveAs_OntoAFileOpenInAnotherTab_IsRefused()
    {
        using WorkspaceHarness harness = new();
        string path = harness.Folder.PathOf("open.edraw");
        await harness.Store.SaveAsync(path, OneShape, TestContext.Current.CancellationToken);
        await harness.Workspace.OpenFilesAsync([path]);
        byte[] before = File.ReadAllBytes(path);

        harness.Workspace.NewCommand.Execute(null);
        DocumentTabViewModel tab = harness.Workspace.ActiveTab!;
        harness.Prompts.SavePaths.Enqueue(path);
        await harness.Workspace.SaveAsCommand.ExecuteAsync(null);

        Assert.Null(tab.FilePath);
        Assert.Equal(before, File.ReadAllBytes(path));
        (string title, string message) = Assert.Single(harness.Messages.Errors);
        Assert.Equal("Could not save open.edraw", title);
        Assert.Contains("another tab", message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveAs_OntoTheTabsOwnFile_Saves()
    {
        using WorkspaceHarness harness = new();
        string path = harness.Folder.PathOf("own.edraw");
        await harness.Store.SaveAsync(path, OneShape, TestContext.Current.CancellationToken);
        await harness.Workspace.OpenFilesAsync([path]);
        DocumentTabViewModel tab = harness.Workspace.ActiveTab!;
        tab.Session.Editor.AddShape(new GeometricShape { Id = "second" });

        harness.Prompts.SavePaths.Enqueue(path);
        await harness.Workspace.SaveAsCommand.ExecuteAsync(null);

        Assert.False(tab.IsDirty);
        Assert.Empty(harness.Messages.Errors);
        Assert.Equal(2, (await harness.Store.LoadAsync(path, TestContext.Current.CancellationToken)).Shapes.Count);
    }

    [Theory]
    [InlineData(UnsavedChangesChoice.Cancel, true, 1)]
    [InlineData(UnsavedChangesChoice.Discard, false, 1)]
    [InlineData(UnsavedChangesChoice.Save, false, 2)]
    public async Task AnEditMadeDuringTheSaveOfAClosingTab_IsAskedAbout(UnsavedChangesChoice second, bool kept, int saves)
    {
        FakeDiagramStore store = new();
        FakeUnsavedChangesPrompt unsaved = new();
        WorkspaceViewModel workspace = new(
            new DocumentFiles(store, new FileFailures(new FakeMessageService(), new FailureText("/logs/app.log"), NullLogger<FileFailures>.Instance), new StatusMessages()),
            new DiagramSessionFactory(ApproximateTextMeasurer.Instance),
            new FakeFilePrompts(),
            unsaved,
            new ActiveSession());
        workspace.NewCommand.Execute(null);
        DocumentTabViewModel tab = workspace.ActiveTab!;
        tab.FilePath = "plan.edraw";
        Edit(tab);
        unsaved.Answers.Enqueue(UnsavedChangesChoice.Save);
        unsaved.Answers.Enqueue(second);
        TaskCompletionSource writing = new();
        store.SaveGate = writing.Task;

        Task close = workspace.CloseTabCommand.ExecuteAsync(tab);
        Edit(tab);
        store.SaveGate = Task.CompletedTask;
        writing.SetResult();
        await close;

        Assert.Equal(["plan.edraw", "plan.edraw"], unsaved.AskedAbout);
        Assert.Equal(kept, workspace.Tabs.Contains(tab));
        Assert.Equal(saves, store.Saved.Count);
        Assert.Equal(saves, store.Saved[^1].Shapes.Count);
    }
}
