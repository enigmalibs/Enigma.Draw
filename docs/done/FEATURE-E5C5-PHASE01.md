# FEATURE-E5C5-PHASE01 — Shape palette & inline text editing

## Summary

Diagrams can now be built from scratch. A 208-pixel shape palette on the left (*Standard* and
*Flowchart*, 19 entries from `ShapeCatalog`, each a themed `ShapeThumbnail` with a tooltip) adds the
clicked shape in the middle of the view, selected, as one undo step; repeated adds cascade by
(16, 16). A shape's text is edited in place — double-click or `F2` opens a text box over the
shape at the current zoom; `Enter` commits (one undo step, none if unchanged), `Shift+Enter` breaks
the line, `Esc` cancels, losing focus or moving the view commits. *View → Shapes Panel* toggles the
palette and is saved (`AppSettings.ShowPalette`).

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Editing/ShapeCatalog.cs`, `src/Enigma.Draw.Core/Interaction/TextEditing.cs`
- `src/Enigma.Draw.Desktop/Controls/ShapeThumbnail.cs`, `ViewModels/PaletteViewModel.cs`, `Views/PaletteView.axaml(.cs)`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/{ShapeCatalogTests,DiagramEditorTemplateTests}.cs`,
  `Interaction/TextEditingTests.cs`; `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/PaletteViewModelTests.cs`,
  `Views/{InlineEditorTests,PaletteViewTests}.cs`

Modified: `Core/Editing/DiagramEditor.cs` (`AddFromTemplate`), `Core/Interaction/InteractionController.cs`
(`TextEditRequested`, `RequestTextEdit`), `Core/Settings/AppSettings.cs`, `Desktop/Controls/DiagramCanvas.cs` (F2),
`Desktop/Views/{DiagramView.axaml(.cs),MainWindow.axaml}`, `Desktop/ViewModels/{ViewCommandsViewModel,MainWindowViewModel}.cs`,
`Desktop/Extensions/ServiceCollectionExtensions.cs`, `tests/…/CompositionRootTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-E5C5.md`.

## Deviations & follow-ups

- `ShapeCatalog.Find(key)` was added (tests and later phases look entries up by key).
- A text shape's thumbnail draws a semi-bold "T" sized to the thumbnail rather than the shape's
  text at 13 px scaled down, which would be unreadable at 40 px.
- `F2` is handled by the canvas (which has the focus), not by `DiagramView`.
- A double-click with `Shift`/`Ctrl` held toggles as two clicks; it does not open the editor.
- The editor is at least 80 × 28 px, centred on the shape when the shape is smaller.
- Switching tab while editing commits the edit on the tab left.
- Manual checks were not performed in this unattended run; double-click/type/Enter, `Esc`, `F2`,
  the palette's entries and a thumbnail's colours are covered by headless tests.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Line endings typed into the editor | Stored as `\n` | Files stay identical across platforms | Keeping `\r\n` |
| The palette's visibility binding | `$parent[Window]` to `View.ShowPalette` | The palette's own DataContext is the palette ViewModel | A second copy of the flag on `PaletteViewModel` |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 378 passed, 0 failed (21 new). One fix cycle: an
  inline `Avalonia.Point` in a new test resolved against `Enigma.Avalonia`.
- Doc sweep: nothing documents the palette or the settings file; no document edited.
