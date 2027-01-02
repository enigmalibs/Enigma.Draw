# FEATURE-B654-PHASE06 — Title bar buttons

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Three buttons on the right of the title bar, before the window's own: the theme, About and the settings. The theme button chooses the theme that is not on screen, *System* included, and saves it as the menu does; its icon is the theme a click brings, and its tooltip says it. Both follow the system's own switch.

## Files/modules touched

- Modified: `Services/IThemeService.cs`, `Services/ThemeService.cs`, `ViewModels/SettingsMenuViewModel.cs`, `Views/MainWindow.axaml` (in `src/Enigma.Draw.Desktop`); tests `Infrastructure/FakeThemeService`, `ViewModels/SettingsMenuViewModelTests`; `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`
- Created: test `Views/TitleBarButtonsTests.cs`; `docs/done/FEATURE-B654-PHASE06.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the button's text and state live | `SettingsMenuViewModel`, beside the theme | The button and the menu are one setting |

## Deviations & follow-ups

- The system's own switch is tested through the service's event; a headless run has no system theme to switch.
- Fix cycles used: 1 of 3. A new test read the dialog's view from a property that does not exist.

## Documentation sweep

- The README gets the buttons with PHASE08.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1173 tests, all passed. 9 are new: the switch from each theme, what it says, the places of the buttons, and a click on each.
- The title bar was looked at in both themes, from a headless capture.
