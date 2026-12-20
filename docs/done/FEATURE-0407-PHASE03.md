# FEATURE-0407-PHASE03 — Document tabs & file commands

## Summary

Documents now open in tabs. Core gained the editing foundation — an undo history of immutable
documents, `DiagramEditor` (apply / undo / redo, dirty by reference against the saved document,
change notification) and `DiagramSession` — and the ported `StartupFiles`. The Desktop app has New,
Open, Save, Save As and Close Tab (menu and shortcuts), a tab strip with dirty dots, a tab context
menu and middle-click close, unsaved-changes questions on closing a tab or the window, a status
bar message after a save, and opens the files named on the command line at start-up.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Editing/{UndoHistory,DiagramEditor,DiagramSession}.cs`, `src/Enigma.Draw.Core/Serialization/StartupFiles.cs`
- `src/Enigma.Draw.Desktop/Services/{DiagramSessionFactory,IFilePrompts,FilePrompts,IDocumentFiles,DocumentFiles,IUnsavedChangesPrompt,UnsavedChangesPrompt,UnsavedChangesChoice,IAppShutdown,AppShutdown,StatusMessages}.cs`
- `src/Enigma.Draw.Desktop/ViewModels/{DocumentTabViewModel,StatusBarViewModel,WorkspaceViewModel}.cs`
- `src/Enigma.Draw.Desktop/Views/WorkspaceView.axaml(.cs)`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/{UndoHistoryTests,DiagramEditorTests}.cs`,
  `Serialization/StartupFilesTests.cs`; `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/{FakeFilePrompts,FakeUnsavedChangesPrompt,FakeDiagramStore,WorkspaceHarness}.cs`,
  `Services/DocumentFilesTests.cs`, `ViewModels/{WorkspaceViewModelTests,DocumentTabViewModelTests}.cs`, `Views/WorkspaceViewTests.cs`

Modified: `App.axaml.cs` (start-up files), `Extensions/ServiceCollectionExtensions.cs`,
`ViewModels/MainWindowViewModel.cs`, `Views/MainWindow.axaml(.cs)`,
`tests/…/CompositionRootTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-0407.md`.

## Deviations & follow-ups

- A missing start-up file is reported through the same load path as any other failure
  ("Could not open x.edraw — File not found."), so a file deleted between the parse and the read is
  reported the same way. Start-up arguments that are folders are ignored.
- `IAppShutdown` keeps the sibling's `ExitDiscardingChanges` / `DiscardChangesOnExit`; nothing calls
  the former yet. `MainWindowViewModel.MustConfirmClose` honours the latter.
- `WorkspaceViewModel.HasUnsavedChanges` was added for the window's close check.
- The manual run (`dotnet run -- a.edraw b.edraw`) was not performed in this unattended run; the
  workspace rules are covered by tests over real files.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which document a save marks saved | The one captured when the write started, and only if it is still current | An edit made while the write was in flight stays dirty | Marking whatever is current after the await |
| Close All with a cancel midway | Stops there; tabs already closed stay closed | The answer applies to the tab asked about; the rest is the user's to retry | Rolling back the closed tabs |
| Save As suggested name for an untitled tab | `Untitled-n.edraw` | The picker gets an extension to start from | An empty name |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 169 passed, 0 failed (60 new).
