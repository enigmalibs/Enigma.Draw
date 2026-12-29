# FEATURE-5595-PHASE01 — End position model & outline geometry

## Summary

The model and geometry behind placing a connector end anywhere along a shape's side. There is no UI
yet; PHASE02 adds the drag.

- `ConnectorEnd.Position` (`double?`, 0–1 along a fixed side, in the shape's own frame) and
  `Attached(shapeId, side, position = null)`.
- `PathData.Flatten(segmentsPerCurve = 16)`: figures as polylines. Cubics are sampled; SVG endpoint
  arcs are converted to centre form (radii grown when too small) and sampled at 16 pieces a quarter
  turn.
- `ConnectorGeometry.AnchorPoint(shape, side, position)`: `null` gives the usual anchor. Otherwise the
  first crossing of the flattened outline by the line across the shape at that position, coming in
  from the side (box for non-geometric shapes, box side as fallback), turned with the shape. `Locate`
  uses it for fixed sides; on `Auto` the position is ignored.
- `DiagramValidator`: a position is clamped to 0–1, and dropped when not finite, on `Auto` sides and
  on free ends. A valid end stays reference-equal.
- `docs/file-format.md`: the `position` row and a sentence on positioned ends.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Model/ConnectorEnd.cs`
- Modified: `src/Enigma.Draw.Core/Rendering/PathData.cs`
- Modified: `src/Enigma.Draw.Core/Connectors/ConnectorGeometry.cs`
- Modified: `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`
- Modified: `docs/file-format.md`
- Created: `tests/Enigma.Draw.Core.UnitTests/Connectors/PositionedAnchorTests.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Rendering/PathDataTests.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Serialization/DiagramValidatorTests.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Serialization/DiagramSerializerTests.cs`

## Deviations & follow-ups

- The format version stays 1. `position` is optional, and older builds ignore unknown properties
  (they draw the side's usual anchor), the same as the earlier font additions.
- The outline is flattened on every anchor lookup. Shapes have a handful of segments, so this is
  cheap. A per-shape cache could come later if profiles ever show it.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Arc sampling density | 16 pieces a quarter turn | Under 0.1 unit off the true curve on a 120 × 60 ellipse |
| A line along an outline edge (e.g. position 0 on a rectangle) | Both edge ends count | Gives the corner, so 0 and 1 reach the side's ends |
| Position on `Auto` sides at run time | Ignored by `Locate`, and also dropped by the validator | The automatic side moves, so a position on it means nothing |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 993 passed, 0 failed. New: `Flatten` (lines and
  closing, figures per move, cubic samples, arcs on their ellipse both ways, grown radii);
  positioned anchors (rectangle sides and ends, `null` equals the legacy anchor for every kind and
  side, ellipse, diamond, triangle slant, rounded corner, classifier box, rotation, clamping); routes
  keep the anchor after a move and resize and leave along the side's normal; `Auto` ignores it;
  validator cases; serializer round trip, written only when set.
- **2 fix cycles**, both on test data only: an `int` `InlineData` for a `double?` parameter, then twice
  a miscalculated expected point on the triangle's slanted edge. The product code was not changed.
- Doc sweep: `docs/file-format.md` updated as planned; no other document describes anchors.
