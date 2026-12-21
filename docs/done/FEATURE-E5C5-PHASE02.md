# FEATURE-E5C5-PHASE02 — Colour styles & inspector panel

## Summary

A 260-pixel inspector on the right of the window shows the selection: its heading ("Rectangle",
"3 shapes", "No selection"), the ten palette colours as themed swatches (the selection's colour
ringed in the accent), the shape's text, and its geometry — X, Y, Width, Height, Rotation and, for a
rectangle, the corner radius. A swatch recolours every selected shape and connector as one undo step;
a field commits when it loses focus or on `Enter` (which hands the focus back to the canvas); a
refused value (below the minimum size, not a number) leaves the document and the field snaps back.
Moving or resizing on the canvas updates the fields. *View → Inspector Panel* toggles it and is saved.

## Files/modules touched

Created:
- `src/Enigma.Draw.Desktop/Controls/ColorSwatch.cs`, `ViewModels/InspectorViewModel.cs`, `Views/InspectorView.axaml(.cs)`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramEditorStyleTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/{Controls/ColorSwatchTests,ViewModels/InspectorViewModelTests,Views/InspectorViewTests}.cs`

Modified: `Core/Editing/DiagramEditor.cs` (`SetColor`, `UpdateShape`, `SetText`, `SetCornerRadius`),
`Core/Settings/AppSettings.cs` (`ShowInspector`), `Desktop/ViewModels/{ViewCommandsViewModel,MainWindowViewModel}.cs`,
`Desktop/Views/MainWindow.axaml`, `Desktop/Extensions/ServiceCollectionExtensions.cs`,
`tests/…/CompositionRootTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-E5C5.md`.

## Deviations & follow-ups

- The heading also covers selections the plan did not name: a lone connector reads "Connector", a
  mix of shapes and connectors "N elements"; a rectangle with a corner radius reads "Rounded rectangle".
- `IsMultipleShapes` is true for any selection of two or more elements (shapes or connectors).
- `Enter` without an open document gives the focus to the window, since there is no canvas to take it.
- A swatch button is not focusable, like the palette's, so a click leaves the focus where it was.
- Manual checks (both themes, live canvas update while dragging) were not performed in this
  unattended run; they are covered by the view-model tests and the headless swatch and `Enter` tests.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Rotation typed as 360 or more after rounding | Stored as 0 | `Angles.Normalize` keeps [0, 360) | Storing 360 |
| How a refused field snaps back | Re-read the document, then raise `PropertyChanged` for the field | The binding wrote the refused value into the field | Validation errors on the editor (the plan asks for a snap back) |
| Line endings typed into the Text field | Stored as `\n` | Same rule as the inline editor | Keeping `\r\n` |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 402 passed, 0 failed (24 new). No fix cycle.
- Doc sweep: nothing documents the panels or the settings file; no document edited.
