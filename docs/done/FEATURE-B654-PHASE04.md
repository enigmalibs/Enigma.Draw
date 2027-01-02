# FEATURE-B654-PHASE04 — Navigation bar & settings page

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The window has the shell's navigation bar, on the left with small icons and tooltips: *Diagrams* on top, *Settings* at the bottom. The palette, the tabs and the inspector are the diagrams page; the settings page hides it and gives it back as it was. The settings page has three cards, *Appearance*, *Canvas and panels* and *Export*, over the same ViewModels as the menus. *Settings → All Settings* and Ctrl+, show it, and Esc goes back.

## Files/modules touched

- Created: `ViewModels/ShellViewModel.cs`, `ViewModels/SettingsPageViewModel.cs`, `Views/SettingsPageView.axaml`, `Views/SettingsPageView.axaml.cs` (in `src/Enigma.Draw.Desktop`); tests `ViewModels/ShellViewModelTests.cs`, `Views/SettingsPageTests.cs`; `docs/done/FEATURE-B654-PHASE04.md`
- Modified: `Extensions/ServiceCollectionExtensions.cs`, `ViewModels/MainWindowViewModel.cs`, `ViewModels/SettingsMenuViewModel.cs`, `ViewModels/ShortcutCatalog.cs`, `Views/DiagramView.axaml.cs`, `Views/MainWindow.axaml`, `Views/MainWindow.axaml.cs`, `Views/WorkspaceView.axaml.cs`; tests `CompositionRootTests`, `ViewModels/ShortcutCatalogTests`, `Views/ShellWindowTests`; `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The menu entry's name | *All Settings*, without an ellipsis | It shows a page, it opens no dialog |
| What takes the keyboard on the settings page | The page itself | No key reaches the hidden canvas, and none changes a setting by landing on a control |

## Deviations & follow-ups

- Until PHASE05 the menus and the shortcuts still act on the hidden diagram.
- Fix cycles used: 1 of 3. Two of the new tests looked too early: for the canvas before its first layout, and for a menu's mark before the setting was written.

## Documentation sweep

- The shortcut reference lists Ctrl+, . The README gets the page with PHASE08.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1152 tests, all passed. 12 are new: the bar, the change of page by the pointer, the menu and the keys, the diagram as it was, each row both ways and in the file, and the text being typed.
- Both pages were looked at, from a headless capture.
