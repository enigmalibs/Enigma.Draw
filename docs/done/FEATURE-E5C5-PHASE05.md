# FEATURE-E5C5-PHASE05 — Clipboard & context menus

## Summary

Shapes move through the system clipboard: *Edit → Cut / Copy / Paste / Duplicate* (`Ctrl+X`,
`Ctrl+C`, `Ctrl+V`, `Ctrl+D`) work within a tab, across tabs and between running instances. A
fragment travels as the document JSON under its own `format` (`enigma-draw/clipboard`), so other
text — or a whole diagram file — is never pasted; pasting gives every element a new id, selects what
it added, and steps 20 units further for each paste of the same text in a row. Right-clicking (or
`Apps` / `Shift+F10`) opens a context menu: on empty canvas Paste, Add Shape ▸ (Standard,
Flowchart), Select All and the zoom/origin commands — pasted and added shapes land under the
pointer; on a shape Cut, Copy, Duplicate, Delete, Edit Text, Colour ▸, Bring to Front, Send to Back,
Pin/Unpin, Reset Rotation, Align ▸ and Distribute ▸, acting on the selection.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Editing/{DiagramFragment,DiagramClipboard}.cs`, `src/Enigma.Draw.Core/Interaction/ContextTarget.cs`
- `src/Enigma.Draw.Desktop/Services/{IClipboardService,ClipboardService}.cs` (ported from Enigma.TextEditor, plus `TryGetTextAsync`)
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/{DiagramFragmentTests,DiagramClipboardTests,DiagramEditorClipboardTests}.cs`,
  `Interaction/ContextRequestTests.cs`; `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/FakeClipboardService.cs`,
  `ViewModels/EditCommandsClipboardTests.cs`, `Views/ContextMenuTests.cs`

Modified: `Core/Editing/DiagramEditor.cs`, `Core/Interaction/InteractionController.cs`,
`Desktop/ViewModels/{EditCommandsViewModel,PaletteViewModel}.cs`, `Desktop/Views/{DiagramView.axaml(.cs),MainWindow.axaml}`,
`Desktop/Controls/{DiagramCanvas,ColorSwatch}.cs`, `Desktop/App.axaml.cs`, `Desktop/Extensions/ServiceCollectionExtensions.cs`,
tests `CompositionRootTests.cs`, `ViewModels/EditCommandsViewModelTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-E5C5.md`.

## Deviations & follow-ups

- *Cut* in the view-model copies, waits for the clipboard, then deletes (one undo step) — a
  clipboard that refuses loses nothing. `DiagramEditor.CutSelection()` exists as planned for callers
  without a clipboard to wait on.
- *Paste* (context menu) and *Add Shape* are enabled whenever a document is open; without a context
  point they fall back to the offset paste / the middle of the view. Their `CanExecute` cannot track
  `LastContextPoint`, which raises no change notification.
- The Add Shape and Colour submenus are filled in code-behind from `Palette.Categories` and
  `Inspector.Colors` the first time a menu opens (dynamic nested menu items need container styles
  otherwise); every other entry is XAML bound to the window's view-model.
- `EditCommandsViewModel.EditTextCommand` was added for the shape menu's *Edit Text*.
- `Apps` / `Shift+F10` are handled by the canvas (which has the focus), like `F2`.
- `ColorSwatch`'s disc now follows the control's size (20 px in the inspector's 28 px, as before),
  so it also fits a menu icon.
- A connector is extracted only when selected or joining two selected shapes, and never with an end
  on a shape left out (connector hit-testing arrives with `FEATURE-F434`).
- Pasting into a second running instance was not tried by hand in this unattended run; the fragment
  is plain text on the system clipboard and the cross-tab path is tested.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Paste offset counter after a paste at a point | Reset | The next keyboard paste starts again at (20, 20) | Keep counting |
| Which tab a paste goes into | The one active when the command started | The clipboard read is awaited | The one active after the await |
| Keyboard menu placement | At the pointer (Avalonia's default) | Same code path as a right click | Positioning at the shape |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 512 passed, 0 failed (36 new). One fix cycle: three
  fragment tests expected a connector to a free point to come along unselected, which the plan's
  rule excludes.
- Doc sweep: nothing documents the clipboard or the menus; no document edited.
