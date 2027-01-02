# FEATURE-B654-PHASE02 — Shell window & menu bar

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The window is the library's `ShellWindow`. Its title bar shows the icon and the title on the left, the menu is below it, and the corners have a radius of 6 where Avalonia draws the frame (X11). The dialogs, the overlay and the info bar use the shell's own hosts, so the window places none. The shell's right panel is not set.

## Files/modules touched

- Modified: `src/Enigma.Draw.Desktop/App.axaml.cs`, `Views/MainWindow.axaml`, `Views/MainWindow.axaml.cs`; tests `AppIconTests`, `Services/IconPickerDialogTests`, `Views/HelpDialogTests`, `Views/MainWindowCloseTests`, `Views/MainWindowTests`, `Views/PendingInputTests`; `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`
- Created: `src/Enigma.Draw.Desktop/Assets/app-40.png`, `tests/Enigma.Draw.Desktop.UnitTests/Views/ShellWindowTests.cs`, `docs/done/FEATURE-B654-PHASE02.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The title bar's icon | The 40 px frame of `app.ico`, drawn at 20 | Sharp on a screen at 200 %. A test pins that it is the same frame |

## Deviations & follow-ups

- A dialog now covers what is below the title bar, and leaves the window's own buttons free: the shell's behaviour.
- `app-40.png` is one more copy of the icon to replace when the Branding repository exports it again.
- Not checked on a real screen, nor on Windows: the headless platform draws no frame, so neither the rounded corners nor the shadow.
- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1137 tests, all passed. 7 are new: the title bar, the place of the menu, Alt with a menu's letter, no right panel, the dialog's sizes, the corners, and the icon's frame.
- The window was looked at in both themes, from a headless capture.
