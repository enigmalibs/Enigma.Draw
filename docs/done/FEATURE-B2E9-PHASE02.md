# FEATURE-B2E9-PHASE02 — Connector creation mode

## Summary

A connector kind in the palette, or in the canvas context menu's new *Add Connector* submenu (right
under *Add Shape*, with Standard and UML groups), arms a **connector tool** in the controller:
- Hovering a shape outlines it.
- A press on a shape and a drag to another shape connects them: the armed kind, the active routing,
  and an `Auto` source side. The connector is selected, it is one undo step, and the mode ends.
- A drop on empty canvas leaves a free end, as the handle gesture does.
- A drop on the source shape, or a drag that is too short, creates nothing; the mode stays armed.
- A press on empty canvas does nothing.
- `Esc`, a right click (no menu) or a second click on the armed kind ends the mode. `Esc` during a
  drag cancels only the drag.

The palette marks only the armed kind. A kind click no longer converts the selected connectors (the
inspector and the connector menu still do). The kind armed last becomes the session's active kind,
which the connection handles draw with. The routing buttons are unchanged.

## Files/modules touched

Created:
- `tests/Enigma.Draw.Core.UnitTests/Interaction/InteractionControllerConnectorToolTests.cs`

Modified:
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Desktop/ViewModels/PaletteViewModel.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ShortcutCatalog.cs`
- `src/Enigma.Draw.Desktop/Views/DiagramView.axaml`, `DiagramView.axaml.cs`
- `src/Enigma.Draw.Desktop/Views/PaletteView.axaml`
- Tests: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/PaletteViewModelConnectorTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Views/{ContextMenuTests,PaletteViewTests}.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-B2E9.md`

## Deviations & follow-ups

- **Renames.** `ConnectorItemViewModel.SelectCommand` became `StartCommand`, and
  `PaletteViewModel.SelectConnectorKind` became `BeginConnector`, which returns `bool`. `IsActive`
  keeps its name but now means "armed".
- **One mode at a time.** Arming the connector tool ends a shape placement, and the other way round.
- **Cancel shortcut.** The reference's cancel entry reads "Stop placing or connecting".
- **Manual check.** Not performed in this unattended run.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the drag is drawn | The existing connect gesture (`StartConnecting`, with the `Auto` side) | One preview and one set of drop rules for both ways | A second gesture |
| Selection handles vs. the tool | The tool takes the press, even on a handle | Once armed, a press means "start a connector here" | Letting a handle resize |
| Kind of handle-drawn connectors | `ActiveConnectorKind`, set when a kind is armed | Handles need a kind; the last one chosen is the least surprising | Always Arrow |
| Menu item icons | A `ConnectorThumbnail` per kind, 40 × 16 | Same look as the inspector's kind list | Text only |

## Build/test evidence

Baseline: see `docs/done/FEATURE-B2E9-PHASE01.md` (0 warnings, 798 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 836 passed, 0 failed. 16 new: 13 controller tests for
  the connector tool, palette tests rewritten around arming (no conversion, marks follow the tool
  and the tab), and a headless context-menu test (*Add Connector* sits under *Add Shape*, has 5 + 7
  kinds with thumbnails, and a kind arms the tool).
- No fix cycle.
- Doc sweep: the in-app reference (`ShortcutCatalog`) gained the connector-tool gesture. No prose
  document describes the palette.
