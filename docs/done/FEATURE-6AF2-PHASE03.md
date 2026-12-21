# FEATURE-6AF2-PHASE03 — Selection, hit testing & undo

## Summary

`DiagramEditor` now carries the selection (outside the undo history, pruned after every change) and
*previews* — live edits such as a drag that become one undo step on commit or vanish on cancel —
plus `AddShape`, `DeleteSelection` and `MoveSelection`. Pure `DocumentEdits` (add, replace, move,
cascading delete) and `HitTester` (topmost shape at a point, shapes in a rectangle, rotation-aware)
sit beside it. The canvas outlines selected shapes in the accent colour; an *Edit* menu (Undo, Redo,
Delete, Select All) acts on the active tab, and the status bar counts the selection.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Editing/{DocumentEdits,HitTester}.cs`
- `src/Enigma.Draw.Desktop/ViewModels/EditCommandsViewModel.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/{DocumentEditsTests,HitTesterTests,DiagramEditorSelectionTests,DiagramEditorPreviewTests}.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/EditCommandsViewModelTests.cs`

Modified: `Core/Editing/DiagramEditor.cs`, `Desktop/Controls/DiagramCanvas.cs`,
`Desktop/ViewModels/{StatusBarViewModel,MainWindowViewModel}.cs`, `Desktop/Views/MainWindow.axaml`,
`Desktop/Extensions/ServiceCollectionExtensions.cs`, `tests/…/CompositionRootTests.cs`,
`docs/roadmap.md`, `docs/plan/FEATURE-6AF2.md`.

## Deviations & follow-ups

- The selection holds shape **and connector** ids: `SelectAll` selects both and `DeleteSelection`
  removes selected connectors, ready for `FEATURE-F434`. `SelectedShapes` lists shapes only.
- `Select` ignores unknown ids; `ToggleSelection` of an unknown id does nothing.
- Selecting the same set again raises no `Changed`.
- The selection outline is drawn per frame in screen space, a fresh 1 px pen each frame.
- Manual checks with the sample (Select All, Delete, Undo to the saved state) were not performed in
  this unattended run; the same sequence is covered by `EditCommandsViewModelTests`.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| `Apply` during a preview | Commits the preview first, then applies | Both edits are kept, each its own undo step | Throwing; discarding the preview |
| Undo/Redo during a preview | Cancels the preview and does nothing more | Ctrl+Z mid-drag should drop the drag, not also undo the last step | Undoing past the preview |
| `BeginPreview` while one is under way | No-op, keeping the original base | The first state stays the one a cancel returns to | Throwing |
| Undo enabled while previewing | Yes | It cancels the preview | Disabled |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 290 passed, 0 failed (27 new). One fix cycle: a
  rounding test used 1.005, which is 1.00499… as a double.
- Doc sweep: nothing describes the Edit menu or the selection; no document edited.
