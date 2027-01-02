# FEATURE-B654-PHASE03 — Shell status bar

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The status bar is the library's `ShellStatusBar`, in the shell's place: the message on the left, the zoom and the selection on the right. Its two ends are as high as the bar, so the zoom is pressed over the whole of it, and a long message ends with an ellipsis before the zoom.

## Files/modules touched

- Modified: `src/Enigma.Draw.Desktop/Views/MainWindow.axaml`, `tests/Enigma.Draw.Desktop.UnitTests/Views/ShellWindowTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Views/ShellStatusBarTests.cs`, `docs/done/FEATURE-B654-PHASE03.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The spaces between the items on the right | The application's, in place of the shell's 16 | The zoom is a button with a padding of its own: both would add up |

## Deviations & follow-ups

- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1140 tests, all passed. 3 are new: the place of the bar, the zoom's height and menu, and a long message.
- The window was looked at in both themes, from a headless capture.
