# FEATURE-F434 — Connectors

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-f434-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Connect shapes:

1. connector geometry — anchors, Bezier (default) and straight routing, line ends — and its
   rendering, for the five standard kinds and the seven UML kinds;
2. drawing a connector by dragging from a shape, re-attaching its ends, selecting and deleting it;
3. choosing the kind and the routing, labels, and the connector's inspector and context menu.

## Context & constraints

- Builds on `FEATURE-0407` (the `Connector`, `ConnectorEnd`, `ConnectorKind`, `ConnectorRouting` and
  `AnchorSide` records are already in the model and the file format), `FEATURE-6AF2` (renderer,
  controller, hit testing) and `FEATURE-E5C5` (palette, inspector, context menus, clipboard).
- **Notation is derived, never stored.** A connector stores its `Kind`; the line style and the two
  line ends come from the table below, so a UML relationship cannot be drawn with the wrong arrow.
- A connector's geometry is **computed** from the shapes it is attached to; moving a shape never
  rewrites the connector record.
- Connectors are drawn above all shapes and hit-tested before them.

### Appearance by kind (`ConnectorAppearance.For`)

| `ConnectorKind` | Family | Display name | Line | Source end | Target end |
|---|---|---|---|---|---|
| `Line` | Standard | Line | solid | none | none |
| `Arrow` | Standard | Arrow | solid | none | filled arrow |
| `DoubleArrow` | Standard | Double arrow | solid | filled arrow | filled arrow |
| `DashedLine` | Standard | Dashed line | dashed | none | none |
| `DashedArrow` | Standard | Dashed arrow | dashed | none | filled arrow |
| `Association` | UML | Association | solid | none | none |
| `DirectedAssociation` | UML | Directed association | solid | none | open arrow |
| `Inheritance` | UML | Inheritance | solid | none | hollow triangle |
| `Implementation` | UML | Implementation | dashed | none | hollow triangle |
| `Dependency` | UML | Dependency | dashed | none | open arrow |
| `Aggregation` | UML | Aggregation | solid | hollow diamond | none |
| `Composition` | UML | Composition | solid | filled diamond | none |

Direction conventions: the source is where the drag starts. Inheritance and Implementation point
from the child to the parent/interface; Dependency from the dependent to what it depends on;
Aggregation and Composition carry the diamond at the source — the whole — so they are drawn from the
whole to the part. *Reverse Direction* swaps the ends.

### Line ends (`ConnectorCap`), in world units along the line's direction

| Cap | Shape | Filled | Line shortened by |
|---|---|---|---|
| `None` | — | — | 0 |
| `FilledArrow` | triangle, length 10, half-width 4 | stroke colour | 8 |
| `OpenArrow` | two strokes, length 10, half-width 5 | no | 0 |
| `HollowTriangle` | closed triangle, length 12, half-width 7 | no | 12 |
| `HollowDiamond` | diamond, length 16, half-width 5 | no | 16 |
| `FilledDiamond` | diamond, length 16, half-width 5 | stroke colour | 16 |

Hollow caps have no fill at all: the line stops at the cap's base, so nothing shows through, and a
transparent export stays transparent.

## Decisions

| Decision | Rationale |
|---|---|
| One `Connector` type; standard and UML differ only by `Kind` | Same geometry and interaction; the family only groups the palette |
| Four anchors per shape (top, right, bottom, left) plus `Auto`, which picks the side facing the other end | Predictable, and enough for Bezier and straight routing |
| Bezier control points leave each attached end perpendicular to its side, at `clamp(distance / 2, 30, 150)` | The familiar draw.io curve, with no parameter to store |
| An end dropped on empty canvas stays free (a point) | Arrows that point at nothing in particular are part of diagrams |
| A connector cannot join a shape to itself | Keeps routing simple; the validator already drops such connectors |
| New connectors use the "active" kind and routing — the last ones chosen in the palette (start: Arrow, Bezier) | Draw several of the same kind without re-choosing |
| Three labels per connector: middle, source, target | Names in the middle, multiplicities or roles at the ends |
| Deleting a shape deletes the connectors attached to it (already in `DocumentEdits.Delete`) | No dangling references |
| Orthogonal routing and waypoints are out | The draft asks for Bezier or straight only |

## PHASE01 — Connector geometry & rendering

**Status:** DONE
**Branch:** `feature/feature-f434-phase01-connector-geometry`

### Steps

1. Core `Connectors/`:
   - `enum ConnectorCap { None, FilledArrow, OpenArrow, HollowTriangle, HollowDiamond,
     FilledDiamond }`; `enum ConnectorFamily { Standard, Uml }`;
   - `ConnectorAppearance(StrokeDash Dash, ConnectorCap SourceCap, ConnectorCap TargetCap)` with
     `static For(ConnectorKind)` — the table above;
   - `ConnectorCaps.Build(ConnectorCap cap, Point2D tip, Point2D direction)` → `(PathData? Path,
     bool Filled, double Inset)`; `direction` is the unit vector pointing at the tip — the table
     above.
2. Core `Connectors/ConnectorGeometry`:
   - `Point2D AnchorPoint(Shape, AnchorSide side)` (not `Auto`) in world coordinates: the midpoint
     of that side of the box, through `ShapeBounds.LocalToWorld`. Exceptions so the anchor lies on
     the outline (with `s` as in `ShapeGeometry`): `Triangle` left `(w/4, h/2)`, right `(3w/4, h/2)`;
     `Parallelogram` and `Trapezoid` left `(s/2, h/2)`, right `(w − s/2, h/2)`;
   - `Point2D OutwardDirection(Shape, AnchorSide)`: the side's unit normal, rotated with the shape;
   - `AnchorSide ResolveSide(Shape, Point2D toward)`: bring `toward` into the shape's local frame;
     with `dx`, `dy` from the centre: `|dx| / w ≥ |dy| / h` → `Right` or `Left` by the sign of `dx`,
     else `Bottom` or `Top` by the sign of `dy`;
   - `record ConnectorRoute(Point2D Start, Point2D End, Point2D Control1, Point2D Control2, bool
     IsBezier)` with `Point2D PointAt(double t)`, `Point2D TangentAt(double t)` (unit, in the
     direction of travel; falls back to `End − Start` where the derivative vanishes),
     `IReadOnlyList<Point2D> Flatten(int segments = 24)` (two points for a straight route),
     `Rect2D Bounds`;
   - `bool TryRoute(Connector, DiagramDocument, out ConnectorRoute route)`: for an attached end the
     side is `end.Side`, or for `Auto` `ResolveSide(shape, reference)` where `reference` is the
     other end's shape centre or free point; its point is `AnchorPoint`, its direction
     `OutwardDirection`. A free end is its `Point`, with no direction. Straight: the two points.
     Bezier: `d = clamp(|End − Start| / 2, 30, 150)`; `Control1 = Start + dirS × d`, or
     `Start + (End − Start) / 3` for a free source; `Control2` likewise from the target. False when a
     referenced shape is missing or `|End − Start| < 1`.
3. `DiagramRenderer`: after the shapes, every connector whose route exists (and whose bounds,
   inflated by 20, meet `visibleWorld`); also `RenderConnector(Connector, DiagramDocument,
   IDrawingSurface, DiagramTheme)`. Stroke colour: the theme's `ConnectorStroke` for
   `ShapeColor.Default`, else the entry's stroke; thickness 1.5; dash from the appearance.
   - Caps: the target cap is built at `End` along `TangentAt(1)`, the source cap at `Start` along
     `−TangentAt(0)`; each end is then pulled back by its inset along that direction (for a Bezier
     the neighbouring control point moves by the same vector). Caps are stroked solid, 1.5.
   - Line: `M Start C Control1 Control2 End`, or `M Start L End`; never filled.
   - Labels, when not empty: `Label` at `PointAt(0.5)`, 12 px, centred on the point, over a rounded
     rectangle (radius 3, padding 3) in the theme's `CanvasBackground`; `SourceLabel` at
     `PointAt(0.15)` and `TargetLabel` at `PointAt(0.85)`, 11 px, centred 12 units to the left of
     the direction of travel, no background. Text in the theme's `Text` colour.
4. `HitTester`: `Connector? ConnectorAt(DiagramDocument, Point2D world, double tolerance)` — distance
   to the flattened route; `string? ElementAt(doc, world, tolerance)` — connectors first, topmost
   last-drawn first, then `ShapeAt`; `ElementsIn(doc, Rect2D)` — `ShapesIn` plus connectors with a
   flattened point inside. `DiagramBounds.Of` includes route bounds.
5. `docs/samples/connectors.edraw`: pairs of shapes joined by each of the twelve kinds, half Bezier
   and half straight, one with all three labels, one with a free end, one between rotated shapes.
6. Tests — Core `ConnectorAppearanceTests` (a theory over the twelve kinds), `ConnectorCapsTests`
   (tip position, inset and fill per cap), `AnchorTests` (each side; a shape rotated 90° — its `Top`
   anchor is at the right of its bounding box; triangle and parallelogram anchors lie on the
   outline), `ResolveSideTests` (four directions; a wide flat shape; a rotated shape),
   `ConnectorRouteTests` (straight; Bezier control points and the distance clamp; a free end; a
   missing shape; a degenerate route; `PointAt(0)`/`(1)`; tangents), `ConnectorRenderingTests`
   (dashed stroke for `Implementation`; cap count per kind; the line is shortened for a hollow
   triangle; labels drawn only when set), `HitTesterConnectorTests`.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Opening `docs/samples/connectors.edraw` shows the twelve kinds with the line style and ends of
  the table, as smooth curves or straight lines, with their labels; moving a shape (already
  possible) re-routes its connectors live.

## PHASE02 — Connect, re-attach & select

**Status:** TODO
**Branch:** `feature/feature-f434-phase02-connect-reattach`

### Steps

1. `DiagramSession`: `ConnectorKind ActiveConnectorKind` (starts `Arrow`), `ConnectorRouting
   ActiveRouting` (starts `Bezier`), `event EventHandler? ActiveConnectorChanged`.
2. `DiagramEditor`: `AddConnector(Connector)` (becomes the selection), `SetConnectorEnd(string id,
   bool source, ConnectorEnd end)` (refused when it would join a shape to itself),
   `IReadOnlyList<Connector> SelectedConnectors`. `DocumentEdits.Move` also translates the free
   ends of **selected** connectors.
3. Core `Interaction/ConnectionHandles`: `For(Shape, Viewport)` → four `(AnchorSide Side, Point2D
   Screen)`, each 14 screen pixels outward from its anchor; `AnchorSide SnapSide(Shape, Viewport,
   Point2D screen)` → the side whose anchor is within 12 screen pixels, else `Auto`.
4. `InteractionController`:
   - selection uses `HitTester.ElementAt` with a tolerance of 6 screen pixels (in world units) and
     `ElementsIn` for the rubber band, so connectors are selected, toggled and deleted like shapes;
   - hover: while idle, `HoveredShapeId` is the shape under the pointer, or the one whose
     connection handle is under it (so the handles stay reachable); cursor `Cross` on a handle;
   - a left press on a connection handle starts **connecting**: `PreviewConnector` is a connector
     of the active kind and routing from `(shape, side)` to the pointer; while moving, the shape
     under the pointer other than the source is `TargetShapeId` and the preview attaches to it with
     `SnapSide`. Release: over a target → `AddConnector` attached; over nothing → a free target at
     the pointer (rounded); less than 8 screen pixels from the start → nothing. `Cancel` aborts;
   - with exactly one connector selected, `EndHandles` holds its two ends in screen coordinates;
     pressing one drags that end with the same targeting; release calls `SetConnectorEnd` (attached,
     or free at the pointer);
   - dragging a selection moves its shapes and the free ends of its selected connectors; a
     connector whose two ends are attached does not move on its own.
5. `DiagramFragment.Extract`, final rule: a connector is included when it is selected or both its
   ends are on included shapes; an end on a shape left out becomes a free point at the position
   `ConnectorGeometry.TryRoute` gives it in the full document.
6. `DiagramCanvas`: draws the preview connector through `Renderer.RenderConnector`; on the hovered
   shape, when idle, four connection handles (5-pixel `Accent` circles); a 2-pixel `Accent` outline
   on the target shape; the selected connector's route highlighted with a 1-pixel `Accent` halo and
   its two end handles.
7. Tests — Core `InteractionControllerConnectTests`: a drag from a handle to another shape adds an
   attached connector of the active kind (snapped side near an anchor, `Auto` elsewhere), selected,
   in one undo step; a drop on empty canvas leaves a free end; a tiny drag or a drop on the source
   adds nothing; `Esc` cancels; dragging an end re-attaches it or frees it; `SetConnectorEnd` refuses
   a self-join; clicking and rubber-banding select connectors; deleting a shape removes its
   connectors and one undo restores all; moving a selection moves selected free ends.
   `DiagramFragmentConnectorTests` (the final rule; paste remaps). Headless: a simulated drag between
   two shapes creates a connector.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Hovering a shape shows four connection handles; dragging from one to another shape draws a
  connector that follows both shapes when they move, resize or rotate.
- A connector can be selected, deleted, and re-attached by dragging either end, to another shape or
  to empty canvas; copy and paste of connected shapes keeps their connectors.

## PHASE03 — Connector kinds, labels & menus

**Status:** TODO
**Branch:** `feature/feature-f434-phase03-kinds-labels-menus`

### Steps

1. Core `Connectors/ConnectorCatalog`: `ConnectorTemplate(ConnectorKind Kind, ConnectorFamily Family,
   string DisplayName)`; `All` in the order of the table; `ByFamily`.
2. `DiagramEditor`: `SetConnectorKind(ConnectorKind)`, `SetConnectorRouting(ConnectorRouting)`
   (selected connectors), `ReverseConnectors()` (swaps `Source`/`Target` and `SourceLabel`/
   `TargetLabel`), `SetConnectorLabels(string id, string? label, string? sourceLabel, string?
   targetLabel)` (null = unchanged). One history entry each.
3. Inline label: `TextEditPart.ConnectorLabel`; `TextEditing` — text = `Label`; bounds = a 140×28
   world rectangle centred on the route's `PointAt(0.5)`; commit → `SetConnectorLabels`. A left
   double-click on a connector raises `TextEditRequested` for it; the inline editor is single-line
   for this part.
4. Desktop `Controls/ConnectorThumbnail : Control` — `StyledProperty<ConnectorKind> Kind`,
   `StyledProperty<ConnectorRouting> Routing`; draws a sample connector between two free points
   across its bounds with the shared thumbnail renderer.
5. `PaletteViewModel`: `IReadOnlyList<ConnectorGroupViewModel> ConnectorGroups` (Standard, UML), each
   item with `Kind`, `DisplayName`, `bool IsActive`, `ICommand SelectCommand` — sets
   `ActiveConnectorKind` and applies `SetConnectorKind` when connectors are selected;
   `bool IsBezier` / `IsStraight` with `SelectRoutingCommand` doing the same for routing. Refreshed
   on `ActiveConnectorChanged` and when the session changes. `PaletteView`: a *Connectors* expander
   below the shape categories — the two groups as 44×28 toggle-style buttons with a
   `ConnectorThumbnail` and tooltip, the active one marked with the `EnigmaSelectionBrush`; under
   them a two-button routing switch (Bezier / Straight).
6. `InspectorViewModel`, when only connectors are selected: `IsConnectorSelection`; `Kind`
   (`ComboBox` over `ConnectorCatalog.All`, showing the display name), `Routing` (two radio
   buttons), and for a single connector `Label`, `SourceLabel`, `TargetLabel` (`TextEditor`s,
   applied on focus loss); a *Reverse direction* button. The colour swatches already apply. A
   selection mixing shapes and connectors shows the colour section only.
7. `DiagramView`: a third context menu, **Connector menu** (opened for
   `ContextTargetKind.Connector`): Delete, separator, Kind ▸ (two groups separated by a line, twelve
   radio items), Routing ▸ (Bezier, Straight), Reverse Direction, Edit Label, Colour ▸. A new
   `ConnectorCommandsViewModel` (needs `ActiveSession`; exposed as `MainWindowViewModel.Connectors`)
   holds `KindChoices` and `RoutingChoices` as `MenuChoice` lists, `ReverseCommand` and
   `EditLabelCommand`.
8. Tests — Core `ConnectorCatalogTests` (the twelve kinds once each, two families),
   `DiagramEditorConnectorTests` (kind and routing apply to every selected connector; reverse swaps
   ends and end labels; labels; one undo step each), `TextEditingConnectorTests`. Desktop
   `PaletteViewModelConnectorTests` (choosing a kind sets the active kind and converts the selected
   connectors; `IsActive` follows), `InspectorViewModelConnectorTests`,
   `ConnectorCommandsViewModelTests`, headless `ConnectorThumbnailTests` (non-empty rendering for
   every kind).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- The palette lists five standard and seven UML connector kinds with thumbnails; the chosen kind and
  routing are used by the next connector drawn and applied to the selected ones.
- A connector's kind, routing, direction, colour and three labels can be changed from the inspector
  and its context menu; double-clicking it edits the middle label in place.
- Bezier is the default routing; switching to Straight redraws the connector as a straight line.

## Out of scope

- Orthogonal (elbow) routing, waypoints, manually moved control points or labels, line jumps at
  crossings, self-connections, more than four anchors per shape, arbitrary line-end combinations
  outside the twelve kinds, per-connector thickness.
- UML class shapes: `FEATURE-7569`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Model of "standard vs UML" connectors | One record, a `Kind` enum, appearance from a table | Guarantees standard UML notation; one code path | Free start/end/line-style properties — the user could build an invalid UML arrow |
| Anchors | Four sides + `Auto` | Covers Bezier and straight with clear rules | Perimeter intersection (ugly with curves); arbitrary anchor positions |
| Which end carries the diamond | The source (drawn from the whole to the part) | Matches draw.io's presets; Reverse fixes a wrong drag | Diamond at the target |
| Free ends | Allowed | Useful for annotations; needed anyway while re-attaching | Deleting a connector dropped on nothing |
| Where the kind is chosen | An "active kind" in the palette, also applied to the selection | One gesture serves new and existing connectors | A modal "connector tool" |
| Labels | Middle + two end labels on every connector | UML multiplicities need end labels; no reason to restrict them | Labels only on UML kinds |
| Hollow line ends | Unfilled, line shortened | Correct on any background, including transparent exports | Filling with the canvas colour |
