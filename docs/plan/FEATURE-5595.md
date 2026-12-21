# FEATURE-5595 — Connection points along shape sides

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-5595-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-21-uml-panels-connector-ends

## Objective

Dragging the end of a selected connector onto a shape places it **anywhere along a side** of the
shape — not only at the four middles — and the end **stays at that point** when the shapes move.
Shape menus offer to **distribute evenly**, **regroup in the middle** or **return to automatic**
the connection points on the sides of the selected shapes, for tidy diagrams.

## Context & constraints

- `ConnectorEnd`: `ShapeId`, `Side` (`Auto`, `Top`, `Right`, `Bottom`, `Left`), `Point` (free end).
  `ConnectorGeometry.Locate`: `Auto` resolves the side facing the other end
  (`ResolveSide`), a fixed side uses `AnchorPoint(shape, side)` — the middle of the side, on the
  outline for triangles, parallelograms and trapezoids — and leaves along `OutwardDirection`.
- `InteractionController`: creating a connector (connector tool, connection handles) and dragging a
  selected connector's end both resolve the drop with `Drop` → `ConnectionHandles.SnapSide` (a side
  middle within 12 px, else `Auto`). The user likes the automatic behaviour of created connectors.
- Outlines are `PathData` (lines, cubics, SVG-style arcs) from `ShapeGeometry.Outline`; classifiers,
  icons and text shapes are their box.
- File format v1: optional properties are ignored by older readers.

## Decisions

| Decision | Rationale |
|---|---|
| `ConnectorEnd.position`: a number 0–1 along a fixed side (top/bottom: left → right; left/right: top → bottom); absent = the side's middle (today's anchor) | Relative, so it stays at its place on the side when the shape moves or resizes; old files unchanged |
| A positioned end lies on the drawn outline (the outline point straight in from the side at that position); the line leaves along the side's normal | Ends touch ellipses, diamonds and slanted sides |
| Only dragging an existing end places it freely; creating a connector keeps the automatic sides | The draft's split: creation behaviour is "great" |
| Drop near a side (≤ 12 px of the outline) → that side at the pointer's position, snapped to the middle within 6 px; drop deeper inside the shape → `Auto`; elsewhere → free | Free placement, a precise middle, and a way back to automatic |
| Commands act on every side of each selected shape, side by side; automatic ends count on the side they face and become fixed | One action tidies a shape; distributing automatic ends is the common case |
| Distribute orders ends by where their other end lies along the side; positions `(i+1)/(n+1)`; a lone end → middle | No crossings; even spacing |
| *Regroup in the Middle*: every end on its current side, at the middle; *Automatic*: every end back to `Auto` | "Regroup" gathers them at one point; *Automatic* undoes the fixing |
| A *Connection Points* submenu in the shape's context menu and in *Arrange* | The draft's context menu; the Arrange menu mirrors the shape menu as for align/distribute |

## PHASE01 — End position model & outline geometry

**Status:** DONE
**Branch:** `feature/feature-5595-phase01-end-position-geometry`

### Steps

1. `ConnectorEnd.Position` (`double?`); `Attached(shapeId, side = Auto, position = null)`.
2. `PathData.Flatten(int segmentsPerCurve = 16)`: the figures as polylines (lines; cubics sampled;
   SVG endpoint arcs converted to centre form and sampled).
3. `ConnectorGeometry.AnchorPoint(Shape, AnchorSide, double? position)`: `null` → today's
   `AnchorPoint`; else, in local coordinates, the first outline point met going inward from the side
   at that position (top: smallest `y` at `x = p·w`; bottom: largest `y`; left: smallest `x` at
   `y = p·h`; right: largest `x`) on the flattened `ShapeGeometry.Outline` for geometric shapes, on
   the box for the others; the box's side point when nothing is met; turned with the shape.
   `Locate` uses it for fixed sides.
4. `DiagramValidator.NormalizeEnd`: a non-finite position → `null`; clamped to [0, 1]; dropped for
   `Auto` and for free ends.
5. `docs/file-format.md`: the `position` row of *ConnectorEnd*, and a sentence on positioned ends.
6. Tests — Core: `PathData.Flatten` (line, cubic ends, arc on its circle); `AnchorPoint` with a
   position on a rectangle (exact), an ellipse (on the ellipse), a diamond and a triangle (on the
   slanted edge), a rotated shape, `null` equals the legacy anchor, 0 and 1 at the side's ends;
   `TryRoute` starts at the positioned anchor and keeps it after the shape moves and resizes;
   validator cases; serializer round trip (`position` written only when set).

### Acceptance criteria

- A file with `"side": "top", "position": 0.25` draws the end at a quarter of the top side, on the
  outline, and it stays there when the shape is moved, resized or rotated; files without `position`
  draw as before.
- Build with 0 new warnings; all tests pass.

## PHASE02 — Drag an end along a shape's side

**Status:** TODO
**Branch:** `feature/feature-5595-phase02-drag-end-along-side`

### Steps

1. `ConnectionHandles`: `FaceDistance = 12`, `MiddleSnapDistance = 6` (screen px) and
   `SideAt(Shape, Viewport, Point2D screen)` → `(AnchorSide Side, double? Position)?`: for each side,
   the outline point at the pointer's projection (position clamped to [0, 1]); the nearest within
   `FaceDistance`, its position rounded to 4 decimals, or `null` within `MiddleSnapDistance` of the
   middle anchor; `null` when no side is that close.
2. `InteractionController` end drag (`DraggedEnd`, not the creation path): the target is the topmost
   shape whose box, grown by `FaceDistance`, holds the pointer; on its sides → `SideAt`; inside it →
   `Auto`; elsewhere → free; the connector's other shape still refuses the drop. Preview, outline of
   the target and one undo step as today.
3. `ShortcutCatalog`: a *Canvas* line — "Drag a connector end onto a shape's side" → "Attach it at that
   point; drop inside the shape for the automatic side".
4. Tests — Core `InteractionControllerConnectTests` (or a new `…EndPlacementTests`): drop at a quarter
   of the top side → `Top` / 0.25 and the end follows the shape after a move; near the middle →
   `null`; just outside the side → attached; deep inside → `Auto`; on the other shape → unchanged;
   zoomed and rotated cases; creating a connector still gives `Auto`. Desktop `ShortcutCatalogTests`
   still pass (entry present).

### Acceptance criteria

- Dragging a selected connector's end along a shape's side previews and places it exactly under the
  pointer, on the outline; it stays there when shapes move.
- Dropping inside the shape returns the end to the automatic side; connector creation is unchanged.
- Build with 0 new warnings; all tests pass.

## PHASE03 — Distribute & regroup connection points

**Status:** TODO
**Branch:** `feature/feature-5595-phase03-distribute-regroup-points`

### Steps

1. Core `ConnectionPointArrangement` enum (`Distribute`, `Regroup`, `Automatic`) and
   `DiagramEditor.ArrangeConnectionPoints(mode)`: every connector end attached to a selected shape
   (pinned shapes included), its side resolved as routing does; per side as decided above; one undo
   step; `false` when nothing changed. `DiagramEditor.HasConnectionPoints` (any end attached to a
   selected shape) for command state.
2. `ArrangeCommandsViewModel`: `DistributeConnectionPointsCommand`, `RegroupConnectionPointsCommand`,
   `ResetConnectionPointsCommand`, enabled on `HasConnectionPoints`.
3. Menus: *Connection _Points* → *_Distribute Evenly*, *_Regroup in the Middle*, *_Automatic* — in
   `DiagramView.axaml`'s shape menu (after *Distribute*) and `MainWindow.axaml`'s *Arrange* menu.
4. Tests — Core `ConnectionPointArrangementTests`: three ends on a top side → 0.25 / 0.5 (`null`) /
   0.75 ordered by their other ends' x; automatic ends included and fixed; regroup → middles on
   their sides; automatic → `Auto`; one undo; both ends of a connector between two selected shapes;
   unchanged → `false`. Desktop: command enablement (`ArrangeCommandsViewModelTests`), the submenu in
   the shape context menu (`ContextMenuTests`).

### Acceptance criteria

- Right-clicking a shape with several connectors on one side and choosing *Connection Points →
  Distribute Evenly* spaces them evenly along that side without crossings; *Regroup in the Middle*
  gathers them at its middle; *Automatic* returns them to adaptive sides. Each is one undo step.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Free placement while creating a connector; more than one connection point per side handle;
  per-side commands (one side only); distributing along the shape's whole perimeter; obstacle-aware
  routing.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Position model | Fraction 0–1 along a fixed side; absent = middle | Survives moves and resizes; backward compatible | Absolute offset (breaks on resize); a world point (does not follow the shape) |
| Geometry on non-rectangular outlines | On the drawn outline, side normal as direction | Ends touch what is drawn | Box edge (ends float off ellipses) |
| Which gestures | Dragging an existing end only | Creation's automatic behaviour is what the user praised | Also on creation |
| Snapping | Middle within 6 px; interior → automatic | Precision and a way back | No snapping; snapping to quarters |
| Commands' scope | All sides of the selected shapes | Simple and predictable from a shape menu | Only the side right-clicked (hard to aim, hidden rule) |
| Automatic ends in distribute/regroup | Included, then fixed on their side | The usual case is several automatic ends on one side | Ignoring them (distribute would do nothing on fresh diagrams) |
| Order when distributing | By the other end's place along the side | No crossing lines | Current order; connector order |
| Way back to adaptive ends | *Automatic* menu item, and drop inside the shape | Distribute fixes ends; the user must be able to undo that beyond Ctrl+Z | None |
| Where the menu lives | Shape context menu and Arrange menu | As asked; mirrors align/distribute | Context menu only |
