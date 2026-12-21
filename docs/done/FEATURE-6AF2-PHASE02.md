# FEATURE-6AF2-PHASE02 — Zoom, pan & grid

## Summary

Each document now has its own `Viewport` (zoom 10–800 %, pan), kept per tab. The canvas draws the
diagram through it, culls what is off screen, and paints a dot grid that thins out as you zoom out.
`Ctrl`+wheel zooms at the pointer, the wheel and `Shift`+wheel pan, a middle-button drag pans. A
*View* menu (Zoom In/Out, Reset Zoom, Zoom to Fit, Go to Origin, Show Grid) and a status-bar zoom
item with 50 % / 100 % / 200 % / Fit act on the active tab through the new `ActiveSession` service.
Show Grid is the persisted `AppSettings.ShowGrid`.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Editing/{Viewport,DiagramBounds}.cs`
- `src/Enigma.Draw.Desktop/Services/ActiveSession.cs`, `ViewModels/ViewCommandsViewModel.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/{ViewportTests,DiagramBoundsTests}.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/ActiveSessionTests.cs`, `ViewModels/ViewCommandsViewModelTests.cs`

Modified: `Core/Editing/DiagramSession.cs`, `Core/Settings/AppSettings.cs`,
`Desktop/Controls/DiagramCanvas.cs`, `Desktop/ViewModels/{StatusBarViewModel,WorkspaceViewModel,MainWindowViewModel}.cs`,
`Desktop/Views/{MainWindow,DiagramView}.axaml`, `Desktop/Extensions/ServiceCollectionExtensions.cs`,
`tests/…/{WorkspaceHarness,CompositionRootTests,DiagramCanvasTests}.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-6AF2.md`.

## Deviations & follow-ups

- `Viewport.ZoomTo(double)` (zoom about the centre) was added for the status-bar presets.
- Zoom to Fit on an empty document resets to 100 % at the origin rather than doing nothing.
- The status bar's zoom presets reuse `MenuChoice` (the checked entry is the current level);
  `StatusBarViewModel` takes `ViewCommandsViewModel` for the Fit entry's command.
- The canvas's `ShowGrid` binds to `MainWindowViewModel.View.ShowGrid` through `$parent[Window]`,
  falling back to `true` outside the main window.
- Grid dots are one `StreamGeometry` per frame (one draw call), squares of 1.5 px.
- Manual checks (wheel, middle-drag, restart keeps the grid setting) were not performed in this
  unattended run; viewport behaviour, commands, the saved setting and the zoomed render are tested.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Show Grid menu item | `ToggleType=CheckBox`, `IsChecked` one-way, the command toggles and saves | The setting stays the single source of truth | A two-way binding that writes the setting without saving |
| Drift of repeated zoom steps | Snap a zoom within 1e-9 of its 6-decimal rounding | In/out steps return to exactly 100 % | Exact arithmetic only |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 263 passed, 0 failed (34 new). No fix cycle.
- Doc sweep: no document describes the settings file or the canvas; none edited.
