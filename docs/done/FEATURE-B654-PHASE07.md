# FEATURE-B654-PHASE07 — Shell settings

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Six settings customize the window: the menu bar below the title bar or in it, the side and the display of the navigation bar, the title, the status bar and the corner radius. Each changes the window at once, is written, and is what the next window starts with. Their defaults are the layout of the earlier phases, so a settings file of 1.1 loads unchanged.

## Files/modules touched

- Created: `MenuBarPlacement.cs`, `NavigationBarSide.cs`, `NavigationBarDisplay.cs` (in `src/Enigma.Draw.Core/Settings`); `src/Enigma.Draw.Desktop/ViewModels/ShellPreferences.cs`; tests `ViewModels/ShellPreferencesTests.cs`, `Views/ShellSettingsTests.cs`; `docs/done/FEATURE-B654-PHASE07.md`
- Modified: `src/Enigma.Draw.Core/Settings/AppSettings.cs`; `Extensions/ServiceCollectionExtensions.cs`, `ViewModels/ShellViewModel.cs`, `Views/MainWindow.axaml`, `Views/MainWindow.axaml.cs` (in `src/Enigma.Draw.Desktop`); tests `Settings/AppSettingsTests`, `Settings/SettingsLoaderTests`, `CompositionRootTests`, `ViewModels/ShellViewModelTests`; `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A message while the status bar is hidden | It is not shown | A message stays until the next one, so the first "Saved …" would bring the bar back for good; the settings page says it |
| A radius out of range | Refused in the file, as the export scale is; brought back into range when set by the application | The application must never write a file it would refuse |
| A long title beside the menu | 240 px at most, in the title bar only | The title comes first and would push the menu out |

## Deviations & follow-ups

- Below 937 px of width, with the menu in the title bar beside a long title, its last entries are behind the buttons. The default, below the title bar, fits at every width.
- Fix cycles used: 0 of 3.

## Documentation sweep

- The README gets the settings with PHASE08.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1198 tests, all passed. 25 are new: the defaults, a file of 1.1, refused values, each change announced and written once, and in the window the two places of the menu, the four sides, the four displays, the title, the status bar, and a second window started from the same file.
- Two other layouts were looked at, from a headless capture.
