# FEATURE-F434-PHASE02 — Connect, re-attach & select

## Summary

Connectors can now be drawn, re-attached and selected on the canvas. Hovering a shape shows four
connection handles 14 pixels outside its side anchors. Dragging from one draws a preview connector
of the session's active kind and routing (`Arrow` and `Bezier` by default); the shape under the
pointer gets a 2-pixel accent outline. Releasing:
- on another shape attaches the connector there, snapping to the side whose anchor is within 12
  pixels, else `Auto`;
- on empty canvas leaves a free end;
- after a drag under 8 pixels, or on the source shape, adds nothing.

A selected connector gets an accent halo and two end handles; dragging an end re-attaches it or frees
it. Clicks and the rubber band select connectors (hit tolerance 6 screen pixels), so they can be
deleted, copied and toggled like shapes. Moving a selection also moves the free ends of its selected
connectors. Copying keeps a connector when it is selected or joins two copied shapes; an end on a
shape that is not copied becomes a free point where it met that shape.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Interaction/ConnectionHandles.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Interaction/{InteractionControllerConnectTests,ConnectionHandlesTests}.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramFragmentConnectorTests.cs`

Modified:
- `src/Enigma.Draw.Core/Editing/{DiagramSession,DiagramEditor,DocumentEdits,DiagramFragment}.cs`
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Desktop/Controls/DiagramCanvas.cs`
- `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramFragmentTests.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/Controls/DiagramCanvasInputTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-F434.md`

## Deviations & follow-ups

- Two `DiagramFragmentTests` written in E5C5-PHASE05 for the interim extract rule were updated to
  match the final rule this plan specifies.
- Dragging a connector end onto the connector's **other** shape changes nothing. The alternative was
  a free point inside that shape. This matches "a drop on the source adds nothing".
- The controller property is `VisibleConnectionHandles` (with `ConnectorEndHandle` beside it), so it
  does not clash with the static `ConnectionHandles` class.
- `DocumentEdits` gains `AddConnector` and `ReplaceConnector`.
- A right-click on a connector raises `ContextTargetKind.Connector`. DiagramView shows the shape
  menu for it until PHASE03 adds the connector menu. The keyboard menu falls back to the first
  selected connector's middle.
- Connection handles show on pinned shapes too: drawing a connector moves nothing.
- Manual checks were not performed in this unattended run. A headless test drags between two shapes.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Handle precedence on press | Selection handles, then end handles, then connection handles, then elements | The rotate handle (24 px) and the top connection handle (14 px) can overlap; the selected shape's own handles win | Connection handles first |
| How a selected connector is highlighted | A round-capped accent line 1 px wider on each side, with the connector redrawn on top | A true halo without offset curves | A semi-transparent accent overlay |
| Hover outside any shape | A shape also counts as hovered when one of its handles is under the pointer | A press works without a prior move, so headless tests and quick users behave the same | Only the last hovered shape |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 601 passed, 0 failed (29 new).
- One fix cycle: the test helper added connectors through `Apply`, which recorded an undo step. The
  documents are now built at construction.
- Doc sweep: no document describes selection or the extract rule; nothing to edit.
