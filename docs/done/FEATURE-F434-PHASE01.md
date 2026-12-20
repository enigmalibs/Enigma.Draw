# FEATURE-F434-PHASE01 — Connector geometry & rendering

## Summary

Connectors are drawn. Each kind's line style and ends come from `ConnectorAppearance.For` (never
stored): solid or dashed, with filled or open arrows, hollow triangles and hollow or filled
diamonds, the line stopping at a hollow cap's base so nothing shows through. A connector leaves an
attached shape from the middle of a side — on the outline for triangles, parallelograms and
trapezoids, turned with the shape — picking the side facing the other end when `Auto`; Bezier
routes leave each side perpendicularly at `clamp(distance / 2, 30, 150)`, straight routes join the
two anchors. Labels: the middle one over a rounded patch of canvas colour, the end ones beside the
line. Connectors draw above all shapes, re-route live as shapes move, are hit-tested before shapes,
and count towards the diagram's bounds (Zoom to Fit). `docs/samples/connectors.edraw` shows all
twelve kinds.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Connectors/{ConnectorAppearance,ConnectorCaps,ConnectorRoute,ConnectorGeometry}.cs`
- `docs/samples/connectors.edraw`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Connectors/{ConnectorAppearanceTests,ConnectorCapsTests,AnchorTests,ResolveSideTests,ConnectorRouteTests,ConnectorRenderingTests,HitTesterConnectorTests}.cs`

Modified: `src/Enigma.Draw.Core/Rendering/{DiagramRenderer,ShapeGeometry}.cs`, `src/Enigma.Draw.Core/Editing/{HitTester,DiagramBounds}.cs`,
`tests/Enigma.Draw.Desktop.UnitTests/{Enigma.Draw.Desktop.UnitTests.csproj,Controls/DiagramCanvasTests.cs}`,
`docs/roadmap.md`, `docs/plan/FEATURE-F434.md`.

## Deviations & follow-ups

- `HitTester.ElementsIn` takes a connector whose flattened route **crosses** the area, not only one
  with a flattened point inside it: a straight route flattens to its two ends, so a marquee across
  its middle would otherwise miss it.
- `ConnectorAppearance` also carries `FamilyOf` and `DisplayNameOf` (the table's other two columns),
  for the palette and menus of PHASE02–03; `ConnectorCap` and `ConnectorFamily` live in the same file.
- `ShapeGeometry.RoundedRectangle` became `internal` for the label background.
- A label is split on `\n` and centred line by line; it is not wrapped.
- Manual checks (opening the sample in the app) were not performed in this unattended run; a
  headless test loads the sample and finds the straight arrow's line drawn.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Control points of a straight route | A third and two thirds of the way | Harmless and meaningful if the routing is switched | Copies of the ends |
| Connectors culled against the visible area | Route bounds inflated by 20 | Caps and labels stick out of the route | No culling |
| Which side of the line "left" is | Left of the direction of travel in the y-down world | Source labels sit above a left-to-right line | A fixed screen side |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 572 passed, 0 failed (60 new). One fix cycle: a test's
  pattern on a nullable `Stroke` did not compile.
- Doc sweep: nothing states connectors are undrawn; `docs/file-format.md` is unchanged (no format change).
