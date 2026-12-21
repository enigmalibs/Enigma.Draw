# FEATURE-B2E9-PHASE03 — Connection handles on/off setting

## Summary

The four connection handles around a hovered shape become a persisted preference, *Settings →
Connection Handles*, a check item that is on by default.
- Off: no shape is hovered and no dot appears. A press where a handle would be acts as a press
  anywhere else (select or marquee), so no connector is drawn from the edge of a shape.
- Turning the setting off while a shape shows its handles hides them at once.
- The connector tool (PHASE02) works whatever the setting, so connectors can always be drawn.

The setting goes from `AppSettings.ShowConnectionHandles` through
`SettingsMenuViewModel.ShowConnectionHandles` and `DiagramCanvas.ShowConnectionHandles`, bound like
the grid. From there it reaches `InteractionController.ConnectionHandlesEnabled` of the session shown,
and of every session the canvas is switched to.

## Files/modules touched

Modified:
- `src/Enigma.Draw.Core/Settings/AppSettings.cs`
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Desktop/Controls/DiagramCanvas.cs`
- `src/Enigma.Draw.Desktop/ViewModels/SettingsMenuViewModel.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ShortcutCatalog.cs`
- `src/Enigma.Draw.Desktop/Views/DiagramView.axaml`, `MainWindow.axaml`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Settings/{AppSettingsTests,SettingsLoaderTests}.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Interaction/InteractionControllerConnectTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/SettingsMenuViewModelTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Controls/DiagramCanvasTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-B2E9.md`

## Deviations & follow-ups

- **Menu position.** The item sits right after *Settings → Theme*, before *Export*.
- **Reference wording.** The handle gesture's line now ends with "(Settings → Connection Handles)".
- **Manual check.** Not performed in this unattended run (menu check mark, restart persistence). The
  persistence is the same path the grid and panel toggles already use.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the setting reaches each session | A canvas styled property, pushed into the shown session's controller | Same path as `ShowGrid`; Core stays settings-agnostic | A shared options object injected into every session |
| Hover when off | No shape is hovered at all | Nothing else uses the hover, and no state stays hidden | Hover kept but handles hidden |

## Build/test evidence

Baseline: see `docs/done/FEATURE-B2E9-PHASE01.md` (0 warnings, 798 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 844 passed, 0 failed. 8 new tests:
  - default and loading of the setting (3);
  - controller behaviour with the handles off: no hover, no connector from a handle position, hiding
    on turn-off, the tool still connects (3);
  - the menu toggle flips, writes and notifies (1);
  - a headless canvas test: the property reaches the controller of each session shown (1).
- No fix cycle.
- Doc sweep: the in-app reference was updated. No prose document lists the settings.
