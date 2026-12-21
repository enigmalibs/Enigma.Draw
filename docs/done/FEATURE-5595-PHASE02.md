# FEATURE-5595-PHASE02 — Drag an end along a shape's side

## Summary

Dragging a selected connector's end no longer snaps only to the four side anchors. It attaches
exactly where it is dropped along a shape's side, on the outline, and stays there when the shape
moves, resizes or turns (PHASE01's `Position`). Drawing a new connector is unchanged.

- `ConnectionHandles.FaceDistance` (12 px) and `MiddleSnapDistance` (6 px). `SideAt(shape, viewport,
  screen)` gives, for each side, the outline point level with the pointer; the nearest within 12
  screen px wins. Its position is rounded to 4 decimals, or `null` within 6 px of the side's usual
  anchor. Measured on screen, so it holds at every zoom and rotation.
- `InteractionController.PlaceEnd` (end drags only; creation keeps `Drop` and `SnapSide`): the
  topmost shape whose box, grown by 12 screen px, holds the pointer. Near a side → that side and
  position; inside the box → `Auto`; near the box but far from the outline (an ellipse's corner) →
  the shapes below are tried. Elsewhere the end is free, and the connector's other shape refuses it.
  Preview, target outline and one undo step are as before.
- Shortcuts (Canvas): "Drag a connector end onto a shape's side" → "Attach it at that point; drop
  inside the shape for the automatic side".

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Interaction/ConnectionHandles.cs`
- Modified: `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- Modified: `src/Enigma.Draw.Desktop/ViewModels/ShortcutCatalog.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Interaction/ConnectionHandlesTests.cs`
- Created: `tests/Enigma.Draw.Core.UnitTests/Interaction/InteractionControllerEndPlacementTests.cs`

## Deviations & follow-ups

- Refinement over the plan: when the pointer is in a shape's grown box but neither near its outline
  nor inside its box, the shapes beneath are tried instead of freeing the end at once.
- Follow-up idea: a hover marker showing where the end would land before the press. Today the
  preview appears once the drag starts.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Distance to a side | Along the line through the pointer, to the outline point at its position | The same point `AnchorPoint` places the end at: what you see is where it lands |
| "Inside" for `Auto` | The shape's box, as `HitTester.ShapeAt` | Same rule as selecting and the existing drop |
| Middle snap reference | The side's usual anchor | Gives back the plain, position-less end people had before |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1006 passed, 0 failed; green on the first run. New:
  `SideAt` (each side level with the pointer, middle snap, nothing away from sides, screen distances
  at zoom 2, ellipse outline vs. box corner). End placement: a quarter of a side, kept after a move and
  resize, one undo step; live preview with the target marked; middle snap; inside → `Auto`; away →
  free; the other shape refuses; zoomed reach; rotated shape; drawing a connector still snaps to the
  four anchors. `ShortcutCatalogTests` pass with the new line.
- Doc sweep: no prose document describes dragging connector ends; nothing to update.
