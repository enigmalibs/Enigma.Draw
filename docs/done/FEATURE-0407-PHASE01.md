# FEATURE-0407-PHASE01 — Solution scaffold & themed shell

## Summary

Created the Enigma.Draw solution: root configuration from the house templates (LF), a Core library
with no UI dependency (product identity, settings with quarantine-on-failure loading), and an
Avalonia 12 Desktop app whose themed window has a menu bar (*File → Exit*, *Settings → Theme*),
an empty status bar and the three Enigma.Avalonia.Desktop hosts. The theme setting applies at once
and is persisted; an error reporter logs unhandled exceptions and shows them in the InfoBar.

## Files/modules touched

Created:
- `.gitignore`, `.gitattributes`, `.editorconfig`, `Directory.Build.props`, `Directory.Packages.props`,
  `global.json`, `LICENSE.md`, `RELEASENOTES.md`, `Enigma.Draw.slnx`
- `src/Enigma.Draw.Core/` — `Enigma.Draw.Core.csproj`, `AppInfo.cs`, `ProductVersion.cs`,
  `Configuration/ConfigLoadResult.cs`, `Configuration/ConfigRecovery.cs`, `Settings/AppTheme.cs`,
  `Settings/AppSettings.cs`, `Settings/AppSettingsValidator.cs`, `Settings/SettingsLoader.cs`,
  `Settings/AppPaths.cs`
- `src/Enigma.Draw.Desktop/` — `Enigma.Draw.Desktop.csproj`, `app.manifest`, `Program.cs`,
  `App.axaml(.cs)`, `Extensions/ServiceCollectionExtensions.cs`, `Extensions/TaskExtensions.cs`,
  `Services/{IThemeService,ThemeService,IMessageService,MessageService,ISettingsWriter,SettingsWriter,IErrorReporter,ErrorReporter}.cs`,
  `ViewModels/{MenuChoice,SettingsMenuViewModel,MainWindowViewModel}.cs`, `Views/MainWindow.axaml(.cs)`
- `tests/Enigma.Draw.Core.UnitTests/` — csproj, `AppInfoTests.cs`, `ProductVersionTests.cs`,
  `Settings/{AppSettingsTests,SettingsLoaderTests,TempSettingsFolder}.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/` — csproj, `CompositionRootTests.cs`,
  `Infrastructure/{HeadlessAvaloniaFixture,TempFolder,FakeSettingsWriter,FakeThemeService,FakeMessageService,UiWait,MenuChoiceExtensions}.cs`,
  `Services/ThemeServiceTests.cs`, `ViewModels/SettingsMenuViewModelTests.cs`, `Views/MainWindowTests.cs`

Modified: `docs/roadmap.md`, `docs/plan/FEATURE-0407.md` (status).

## Deviations & follow-ups

- The content panel is `x:Name="ContentArea"`, not `Content`: the generated field would hide
  `ContentControl.Content` (CS0108, an error under `TreatWarningsAsErrors`).
- `.editorconfig` is the full `dotnet-solution-config` template (the `git-repo-hygiene` one is its
  three-rule subset). The templates ship CRLF; they were written LF as the plan asks.
- `UiWait` and `MenuChoiceExtensions` were ported alongside the fakes: later phases' headless tests use them.
- The manual run (a real window, theme surviving a restart) was not performed in this unattended
  run; the headless tests cover the composition, the menu and the theme round trip.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where `ErrorReporter` shows a report raised off the UI thread | Posted to the dispatcher | The InfoBar is a UI element; the unobserved-task hook runs on the finalizer thread | Showing it from the calling thread |
| A failure to show the InfoBar itself | Logged at Warning, not reported again | Reporting it would loop | Swallowing it silently |
| Exit command | Closes the main window through the classic lifetime | A close goes through `OnClosing`, where PHASE03 asks about unsaved work | `desktop.Shutdown()` |

## Build/test evidence

Baseline (run branch `feature/2026-12-20-feature-0407-plus-6` before this dev): no solution existed
— nothing to build or test, so the strict rule applies to every dev of this run.

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors (C# and `AVLN*`).
- `dotnet test --solution Enigma.Draw.slnx` — 47 passed, 0 failed (Core 26, Desktop 21).
- `grep -r "Avalonia" src/Enigma.Draw.Core --include=*.csproj` — no match.
