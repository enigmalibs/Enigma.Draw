# FEATURE-B654-PHASE05 — The hidden diagram is left alone

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

While the settings page is shown, no menu and no shortcut changes, exports or zooms the diagram behind it, and the status bar shows neither zoom nor selection. What is about a tab brings the diagrams back: New, Open (a file already open included), the next and previous tab, and closing, whose question is asked over the diagram it is about. Save works from both pages and changes none.

## Files/modules touched

- Modified: `Services/ActiveSession.cs`, `ViewModels/MainWindowViewModel.cs`, `ViewModels/ShellViewModel.cs`, `ViewModels/WorkspaceViewModel.cs`, `Views/MainWindow.axaml.cs` (in `src/Enigma.Draw.Desktop`); tests `Services/ActiveSessionTests`, `ViewModels/WorkspaceViewModelTests`; `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`
- Created: test `Views/HiddenDiagramTests.cs`; `docs/done/FEATURE-B654-PHASE05.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the commands learn that the diagram is hidden | `ActiveSession.IsShown`: there is no current session while it is off | Every command already handles "no session", so none needed a rule of its own |
| How a tab command shows the page | `WorkspaceViewModel.DiagramsRequested`, which the main ViewModel answers | The workspace stays unaware of pages, and its constructor of a new dependency |
| The keyboard after a dialog | The page shown takes it when nothing visible has it | The dialog gives it back to a control that may be on the page just left |

## Deviations & follow-ups

- Fix cycles used: 0 of 3. The first run of the suite had two failures, both "the dispatcher was still busy after 10 s", while other builds had used up the machine's memory; the same code passed in full when run again, and the two classes on their own.

## Documentation sweep

- Nothing described the earlier behaviour.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1164 tests, all passed. 12 are new: every key binding of the window against a hidden diagram, the commands off and on again, the keys about a tab, a file already open, saving from the settings, and closing the window from them.
