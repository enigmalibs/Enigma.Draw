# CODE-REVIEW-8D27 — [Critical] Save loses text being typed

## Summary

Text typed in the in-place editor or in an inspector field, and not yet committed, is now put into the document
before a save, a close, an exit, a change of tab, an export or a copy as SVG or PNG. Before, Ctrl+S wrote the
old text, showed the tab as saved, and the window then closed without a question.

`ActiveSession.CommitPendingInput()` is the hook; the window supplies what it does. In the inspector the caret
stays in the field, because on the canvas the next Backspace would delete the shape.

## Files/modules touched

- Modified, in `src/Enigma.Draw.Desktop/`: `App.axaml.cs`, `Services/ActiveSession.cs`,
  `Services/ExportService.cs`, `ViewModels/WorkspaceViewModel.cs`, `Views/DiagramView.axaml.cs`,
  `Views/InspectorView.axaml.cs`, `Views/MainWindow.axaml.cs`, `Views/WorkspaceView.axaml.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Views/PendingInputTests.cs`
- Modified, in the same test project: `Services/ActiveSessionTests.cs`, `Services/ExportServiceSvgTests.cs`

## Deviations & follow-ups

- Ctrl+S closes the in-place editor, as clicking elsewhere does; it does not reopen it.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the workspace commits | In the write itself, at the start of a close, and in the `ActiveTab` setter | New, Open and every tab command go through one of the three |
| How a field commits | It loses the focus for a moment | The library's number fields hand their value over only then |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1051 passed (Core 708, Desktop 343).
- New: five tests on the real window and two on the services. Without the hook, the Ctrl+S tests and the
  change-of-tab test fail.
