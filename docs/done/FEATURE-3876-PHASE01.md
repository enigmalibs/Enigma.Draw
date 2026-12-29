# FEATURE-3876-PHASE01 — Draggable panel borders

## Summary

The shapes palette and the inspector can be resized by dragging their inner border. A new
`PanelResizer` control (a `Thumb`) is a 6 px transparent strip over each panel's inner edge. It
shows a resize cursor and an accent line on hover and drag, changes the bound width live, and runs a
command on release. The widths live in `settings.json` (`PaletteWidth`, default 208, 160–480;
`InspectorWidth`, default 260, 200–560), are clamped by `ViewCommandsViewModel`, and are saved once
per drag. A hidden panel hides its strip.

## Files/modules touched

- Created: `src/Enigma.Draw.Desktop/Controls/PanelResizer.cs`
- Modified: `src/Enigma.Draw.Core/Settings/AppSettings.cs`
- Modified: `src/Enigma.Draw.Desktop/ViewModels/ViewCommandsViewModel.cs`
- Modified: `src/Enigma.Draw.Desktop/Views/MainWindow.axaml`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Settings/AppSettingsTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/ViewCommandsViewModelTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/MainWindowTests.cs`

## Deviations & follow-ups

- **No `[Range]` on the widths** (plan step 1 said so): an out-of-range value fails the whole settings
  load, which quarantines the file and resets every setting. The widths are clamped where they are
  read instead (`ViewCommandsViewModel`), and rounded to whole pixels.
- `PaletteView` / `InspectorView` keep their `Width` (208 / 260) as the width when used alone (as the
  tests use them); the window's binding overrides it. The plan said to remove them.
- The strip straddles the edge, 2 px over the panel and 4 px over the canvas (`ZIndex` 1), so the
  palette's scroll bar stays reachable.
- Follow-up: on a narrow window, both panels at their maximum can squeeze the canvas to nothing (the
  inspector is then partly clipped). Dragging a border back recovers; no guard was added.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Validate the widths with `[Range]` | No; clamp on read | A hand-edited width must not reset all settings |
| Resizer design | A `Thumb` subclass with a two-way `PanelWidth`, an `Edge` and a `CompletedCommand`, templated in the window's styles | Testable, MVVM-bound, no code-behind |
| Strip placement | Straddling the edge, mostly over the canvas | Keeps the panel's scroll bar usable |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 947 passed, 0 failed. New: settings defaults;
  `ViewCommandsViewModel` widths read clamped, set clamped and notifying without saving, saved once;
  headless: border drags resize both panels within range and save on release, a real pointer drag
  widens the palette by the distance moved, a hidden panel hides its strip.
- **1 fix cycle**: the first run hung — a test blocked the UI thread on `SetShowInspectorAsync(...)`
  with the real settings writer, and another read the settings file before the asynchronous save
  ended. Rewritten with the toggle command and `fixture.RunAsync` plus `UiWait.UntilAsync`.
- Doc sweep: no prose document describes the panels; nothing to update.
