# FEATURE-B2E9-PHASE01 — Shape placement mode with ghost

## Summary

A click on a palette shape no longer adds it in the middle of the view. It arms a **placement mode**
in the session's `InteractionController`:
- A ghost of the shape, at 50 % opacity, follows the pointer over the canvas.
- The next left click adds the shape centred there, selected, as one undo step, and ends the mode.
  A placed UML classifier opens its name for typing, as before.
- `Esc`, a right click (which opens no menu), a second click on the armed palette entry, or a switch
  of tab ends the mode without adding anything.
- A middle drag or `Space`+drag still pans while a shape is being placed.

The armed palette entry is marked like the active connector kind. The *Icon…* button picks an icon,
then arms its placement; a click on it while an icon is armed gives up. The context menu's
*Add Shape* still adds at the right-click point.

## Files/modules touched

Created:
- `tests/Enigma.Draw.Core.UnitTests/Interaction/InteractionControllerPlacementTests.cs`

Modified:
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Desktop/Controls/DiagramCanvas.cs`
- `src/Enigma.Draw.Desktop/ViewModels/PaletteViewModel.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ShortcutCatalog.cs`
- `src/Enigma.Draw.Desktop/Views/PaletteView.axaml`
- Tests: `tests/Enigma.Draw.Desktop.UnitTests/Controls/DiagramCanvasTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/{PaletteViewModelTests,PaletteViewModelIconTests,PaletteViewModelUmlTests}.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Views/ContextMenuTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-B2E9.md`

## Deviations & follow-ups

- **API renames.** `PaletteViewModel.Add` became `BeginPlacement`, and `AddIconCommand`/`AddIconAsync`
  became `PlaceIconCommand`/`PlaceIconAsync`, which returns `bool`. The palette's item records became
  observable classes, so `IsPlacing` can notify.
- **New palette property.** `PaletteViewModel.IconButton` exposes the *Icon…* button, so its mark can
  be refreshed.
- **Ghost during a pan.** The ghost stays under the pointer through a pan (the only gesture a mode
  allows). The plan did not say either way.
- **Focus and Esc.** `Esc` reaches the canvas only when it has the focus. The palette buttons are not
  focusable, so the focus stays where it was. If it was in an inspector field, a right click or a
  second click on the palette entry still ends the mode.
- **Manual check.** Not performed in this unattended run.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the mode is shown | `PlacementPrototype`, `PlacementGhost`, `IsToolArmed` and the `ToolChanged` event on the controller | The palette and the canvas read the same state; it is testable in Core | Palette-side state |
| How the ghost is drawn | The renderer's `RenderShape` inside `DrawingContext.PushOpacity(0.5)` | It draws exactly what will be added | A dashed outline |
| Icon button while an icon is armed | Gives up without opening the picker | Same toggle as the other entries | Opening the picker again |
| Classifier ghost size | Normalized with the session's measurer | The ghost has the height the editor will give the shape | The approximate catalog size |

## Build/test evidence

Baseline (the run's), taken on `feature/2026-12-21-creation-modes-fonts-selection` after the planning
commit: `dotnet build Enigma.Draw.slnx --no-incremental` gave 0 warnings and 0 errors;
`dotnet test --solution Enigma.Draw.slnx` gave 798 passed and 0 failed. Strict rule applies.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 820 passed, 0 failed. 22 new: 16 controller placement
  tests, 4 palette view-model tests, 1 icon test, and 2 headless canvas tests (half-transparent
  ghost, mode ended on a session switch). Some palette tests were rewritten.
- No fix cycle.
- Doc sweep: the in-app reference (`ShortcutCatalog`) gained the placement gestures. No prose
  document describes the palette, and the README is a one-line title.
