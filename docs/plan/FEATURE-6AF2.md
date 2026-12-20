# FEATURE-6AF2 — Canvas, viewport & selection

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-6af2-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Give every document tab a drawing surface the user can look around and work on:

1. a rendering pipeline that draws the standard shapes of a diagram, in the light and dark themes;
2. zoom, pan, "go to origin", zoom to fit and a dot grid;
3. selection (single, multiple, rubber band), undo/redo, delete;
4. moving with the mouse and the arrow keys;
5. resize and rotate handles, with angle steps and "reset rotation".

Shapes are created by opening a file until `FEATURE-E5C5` adds the palette; the sample file of
PHASE01 is the manual test bed.

## Context & constraints

- Builds on `FEATURE-0407` (model, `DiagramEditor`, `DiagramSession`, tabs). Its architecture rules
  apply — read *Context & constraints* there first.
- **One renderer, three outputs.** Core's `DiagramRenderer` describes a diagram as calls on
  `IDrawingSurface`. The screen and PNG export use `AvaloniaDrawingSurface`; SVG export
  (`FEATURE-D886`) uses a Core surface. Nothing diagram-specific is drawn outside the renderer;
  selection adorners, handles and the grid are drawn by the canvas in screen space and never
  exported.
- **Interaction logic lives in Core.** `InteractionController` receives plain pointer/keyboard
  inputs and drives the editor and viewport; the Avalonia control only translates events and
  paints. Behaviour is therefore tested without a window.
- **`MainWindowViewModel` is the binding root.** Each command ViewModel this item adds
  (`ViewCommandsViewModel`, `EditCommandsViewModel`, `ArrangeCommandsViewModel`) is a singleton
  registered in `AddShell()` and exposed on it as a property (`View`, `Edit`, `Arrange`); the menus
  and key bindings bind through those. It holds no logic of its own.
- The theme is the canvas's `ActualThemeVariant`: Dark → `DiagramTheme.Dark`, anything else →
  `DiagramTheme.Light`.
- Performance target: smooth interaction with 500 shapes. Shapes outside the visible world
  rectangle are skipped; text layouts and parsed icon geometries are cached in the Avalonia surface.
- Pixel-reading helper for headless tests: port the `Frame` class at the end of the sibling's
  `tests/Enigma.TextEditor.Desktop.UnitTests/Views/HexSelectionViewTests.cs` into
  `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/RenderedFrame.cs`.

### Theme colours (`DiagramTheme`)

| | Light | Dark |
|---|---|---|
| `CanvasBackground` | `#F7F8FA` | `#1E1F22` |
| `GridDot` | `#D1D3D8` | `#393B40` |
| `Text` | `#1E1F22` | `#DFE1E5` |
| `ConnectorStroke` | `#4E5157` | `#9DA0A8` |
| `Accent` (selection) | `#3574F0` | `#3574F0` |

| `ShapeColor` | Light fill | Light stroke | Dark fill | Dark stroke |
|---|---|---|---|---|
| `Default` | `#FFFFFF` | `#6F737A` | `#2B2D30` | `#9DA0A8` |
| `Red` | `#FAD4D4` | `#C75450` | `#4A2B2B` | `#E08A87` |
| `Orange` | `#FBE0C8` | `#C77D3A` | `#4A3626` | `#E0A36E` |
| `Yellow` | `#FAF0C0` | `#B8962E` | `#473F22` | `#D9BE62` |
| `Green` | `#D5EFD3` | `#4E9A54` | `#2A4230` | `#7FC987` |
| `Teal` | `#CDEDEA` | `#3B9A93` | `#23413F` | `#6CC7BF` |
| `Blue` | `#D3E3FB` | `#4A7FD6` | `#25364F` | `#7AA7F5` |
| `Purple` | `#E4D8F7` | `#8560C4` | `#372C4D` | `#B195E6` |
| `Pink` | `#F8D6E8` | `#C2578F` | `#472A3A` | `#E38DBB` |
| `Gray` | `#E6E8EB` | `#7A7E85` | `#393B40` | `#9DA0A8` |

Text drawn on a shape uses the theme's `Text` colour in every palette entry.

## Decisions

| Decision | Rationale |
|---|---|
| Custom-drawn `DiagramCanvas : Control` overriding `Render`, not an `ItemsControl` of shape controls | One code path for screen, PNG and SVG; exact control of zoom, rotation and hit testing |
| Own path type (`PathData`, built by `PathBuilder`) rather than SVG strings | No string parsing per frame; converts to a `StreamGeometry` and to an SVG `d` attribute alike |
| Text measured through `ITextMeasurer` (Avalonia `TextLayout` in the app, `ApproximateTextMeasurer` in Core tests) | Core lays text out — wrapping, centring — identically for every output |
| Zoom 10 %–800 %, step ×1.25; `Ctrl`+wheel zooms at the pointer; wheel pans vertically, `Shift`+wheel horizontally; middle-drag or `Space`+drag pans | The conventions of draw.io and most editors |
| "Origin" = world (0, 0) at the viewport's top-left corner, zoom unchanged | New documents start there; exported coordinates start there |
| Dot grid every 20 units, on by default, a persisted setting; no snapping | Gives panning and zooming something to move against; snapping was not asked for |
| Arrow keys move by 1 unit; `Shift` 10; `Ctrl` 50 | The draft asks for two modifier increments; 1/10 is the common pair, 50 a coarse third |
| Free rotation rounds to 1°; `Shift` snaps to 15°, `Ctrl` to 5° | The draft's "shift or enter" read as Shift or Ctrl; whole degrees keep files clean |
| Resize and rotate handles appear for exactly one selected, unpinned shape | Group resize of rotated shapes is ill-defined; multi-selection still moves, aligns, recolours |
| A drag is one undo step, committed on release; `Esc` cancels it | Expected of any editor |
| Selection is not part of undo history; after undo/redo it is pruned to what still exists | Undoing should not replay clicks |

## PHASE01 — Rendering pipeline & canvas control

**Status:** DONE
**Branch:** `feature/feature-6af2-phase01-rendering-canvas`

### Steps

1. Core `Rendering/` primitives:
   - `ColorValue(byte A, byte R, byte G, byte B)`: `Parse("#RRGGBB" | "#AARRGGBB")`, `ToHex()`;
   - `enum StrokeDash { Solid, Dashed, Dotted }`; `Stroke(ColorValue Color, double Thickness,
     StrokeDash Dash = Solid)`; dash patterns in world units: Dashed `8 5`, Dotted `2 4`;
   - `TextStyle(double FontSize, bool Bold = false, bool Italic = false, bool Underline = false)`;
     `TextMetrics(double Width, double Height, double Baseline)`; `TextLine(string Text, Point2D
     Origin, double Baseline)` — `Origin` is the line box's top-left;
   - `ITextMeasurer { TextMetrics Measure(string text, TextStyle style); }`;
     `ApproximateTextMeasurer` (width `0.6 × FontSize × length`, height `1.4 × FontSize`, baseline
     `FontSize`);
   - `enum PathVerb { MoveTo, LineTo, CubicTo, ArcTo, Close }`, `PathSegment`, immutable `PathData`
     (`ImmutableArray<PathSegment> Segments`, `string ToSvg()` — invariant culture, at most 2
     decimals), `PathBuilder` (`MoveTo`, `LineTo`, `CubicTo(c1, c2, end)`, `ArcTo(rx, ry, largeArc,
     clockwise, end)`, `Close`, `Build`);
   - `IDrawingSurface`: `PushTransform(Matrix2D)`, `PopTransform()`, `DrawPath(PathData, ColorValue?
     fill, Stroke? stroke)`, `DrawSvgPath(string svgPathData, ColorValue fill, double opacity)`,
     `DrawText(TextLine line, TextStyle style, ColorValue color)`.
2. Core theme: `enum DiagramThemeKind { Light, Dark }`, `ShapeStyle(ColorValue Fill, ColorValue
   Stroke, ColorValue Text)`, `DiagramTheme` (`Kind`, the five scalars above, `ShapeStyle
   Resolve(ShapeColor)`, static `Light`, `Dark`, `For(DiagramThemeKind)`) with the exact values of
   the tables above.
3. Core `Rendering/ShapeGeometry` — local coordinates, the shape's box is `(0,0)–(w,h)`:
   `PathData Outline(GeometricShape)` and `PathData? Details(GeometricShape)` (stroke only):
   - `Rectangle`: rounded by `r = clamp(CornerRadius, 0, min(w,h)/2)`; `Terminator`: `r = min(w,h)/2`;
   - `Ellipse`: two arcs; `Diamond`: `(w/2,0) (w,h/2) (w/2,h) (0,h/2)`; `Triangle`: `(w/2,0) (w,h)
     (0,h)`;
   - with `s = min(0.2w, h)`: `Parallelogram` `(s,0) (w,0) (w−s,h) (0,h)`; `Trapezoid` `(s,0) (w−s,0)
     (w,h) (0,h)`; `Hexagon` with `s = min(0.25w, h/2)`: `(s,0) (w−s,0) (w,h/2) (w−s,h) (s,h) (0,h/2)`;
   - `Cylinder`, `c = min(0.15h, w/2)`: from `(0,c)` the upper half-ellipse to `(w,c)`, down to
     `(w,h−c)`, the lower half-ellipse to `(0,h−c)`, close; detail: the lower half of the top ellipse;
   - `Document`, `d = min(0.12h, 12)`: `(0,0) (w,0) (w,h−d)`, cubic with controls `(0.75w, h−3d)`,
     `(0.25w, h+d)` to `(0,h−d)`, close;
   - `PredefinedProcess`: rectangle; detail: vertical lines at `x = m` and `x = w−m`, `m = min(10,
     w/4)`;
   - `Note`, `f = min(14, w/2, h/2)`: `(0,0) (w−f,0) (w,f) (w,h) (0,h)`; detail: `(w−f,0) (w−f,f)
     (w,f)`;
   - `Text`: the plain rectangle (hit area only, never painted).
4. Core `Editing/ShapeBounds`: `Matrix2D LocalToWorld(Shape)` (`CreateTranslation(X, Y) *
   CreateRotation(Rotation, Center)`), `Point2D WorldToLocal(Shape, Point2D)`, `IReadOnlyList<Point2D>
   WorldCorners(Shape)`, `Rect2D WorldAabb(Shape)`.
5. Core `Rendering/TextWrapper.Layout(string text, double maxWidth, TextStyle style, ITextMeasurer)`
   → lines with metrics: split on `\n`, then greedy word wrap; a single word wider than `maxWidth`
   stays whole on its own line.
6. Core `Rendering/DiagramRenderer(ITextMeasurer measurer)`:
   `Render(DiagramDocument, IDrawingSurface, DiagramTheme, Rect2D? visibleWorld = null)` — shapes in
   list order, skipping those whose `WorldAabb` misses `visibleWorld`; `RenderShape(Shape,
   IDrawingSurface, DiagramTheme)`. For a `GeometricShape`: push `LocalToWorld`; unless `Kind` is
   `Text`, `DrawPath(outline, style.Fill, new Stroke(style.Stroke, 1.5))` then the details with no
   fill; the text at font size 13, wrapped to `w − 16`, each line centred horizontally and the block
   centred vertically, in `style.Text` (for `Kind == Text` with a non-default colour: `style.Stroke`);
   pop. An unknown `Shape` subtype is skipped.
7. `DiagramSession` gains a constructor parameter `ITextMeasurer measurer` and the properties
   `Measurer` and `Renderer`. `DiagramSessionFactory` takes `ITextMeasurer` from the container.
8. Desktop `Rendering/`:
   - `AvaloniaTextMeasurer : ITextMeasurer` (singleton) over `TextLayout` with
     `FontFamily.Default`, bold → `FontWeight.Bold`, italic → `FontStyle.Italic`; results cached in a
     dictionary cleared when it passes 4096 entries;
   - `AvaloniaDrawingSurface(DrawingContext context) : IDrawingSurface` — `PathData` →
     `StreamGeometry`; immutable brushes and pens cached per colour/stroke (round joins; dotted uses
     round caps); `PushTransform` keeps the `DrawingContext.PushedState` on a stack; `DrawSvgPath`
     through `Geometry.Parse`, cached per string; `DrawText` through a cached `TextLayout`, underline
     as a text decoration;
   - `DiagramThemes.From(ThemeVariant)`.
9. Desktop `Controls/DiagramCanvas : Control` — `StyledProperty<DiagramSession?> Session`,
   `ClipToBounds = true`; subscribes to the session's `Editor.Changed` (and unsubscribes from the
   previous session) to `InvalidateVisual()`; also invalidates when `ActualThemeVariant` changes.
   `Render`: fill `Bounds` with the theme's `CanvasBackground`, then
   `Session.Renderer.Render(document, surface, theme)`.
10. Desktop `Views/DiagramView.axaml` (`x:DataType="vm:DocumentTabViewModel"`): a `Panel` holding
    `<controls:DiagramCanvas Session="{Binding Session}" />`. `WorkspaceView` shows it for the active
    tab in place of the summary text (`DataContext="{Binding ActiveTab}"`); the no-tab hint stays.
11. `docs/samples/shapes.edraw`: one shape of every `ShapeKind` in a grid, each with a short text,
    using several `ShapeColor`s, one rounded rectangle (`cornerRadius` 12) and one shape rotated 30°.
12. Tests — Core, with a `RecordingSurface` test double listing the calls it receives:
    `ColorValueTests`, `PathDataTests` (`ToSvg` of each verb), `ShapeGeometryTests` (every kind
    yields a closed outline inside its box; corner-radius clamp), `ShapeBoundsTests` (AABB of a shape
    rotated 90°), `TextWrapperTests`, `DiagramThemeTests` (both themes define all ten colours; the
    fills are distinct), `DiagramRendererTests` (one push/pop pair per shape; `Text` draws no path;
    culling; text centred). Desktop: `AvaloniaTextMeasurerTests` (wider text measures wider);
    headless `DiagramCanvasTests` — a canvas showing one red rectangle renders the Light red fill at
    its centre pixel and the canvas background at a corner, and the Dark values under
    `ThemeVariant.Dark`; a test loading `docs/samples/shapes.edraw` (copied to the test output).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Opening `docs/samples/shapes.edraw` shows the thirteen shapes with their texts, pastel fills and
  darker outlines; switching *Settings → Theme* repaints the canvas and the shapes at once.
- `Enigma.Draw.Core` still has no Avalonia reference.

## PHASE02 — Zoom, pan & grid

**Status:** DONE
**Branch:** `feature/feature-6af2-phase02-zoom-pan-grid`

### Steps

1. Core `Editing/Viewport`: `const MinZoom = 0.1`, `MaxZoom = 8.0`, `ZoomStep = 1.25`; `double Zoom`
   (starts at 1), `Point2D Pan` (the world point at the viewport's top-left), `Size2D Size` (screen
   size, set by the control), `event EventHandler? Changed`; `ToWorld(Point2D screen)` =
   `screen / Zoom + Pan`, `ToScreen(Point2D world)`, `Rect2D VisibleWorld`, `Matrix2D WorldToScreen`;
   `PanBy(double screenDx, double screenDy)` (the content follows the pointer:
   `Pan -= delta / Zoom`), `ZoomAt(Point2D screenAnchor, double zoom)` (clamped; the world point
   under the anchor stays put), `ZoomIn()` / `ZoomOut()` (about the viewport centre), `ResetZoom()`
   (100 % about the centre), `GoToOrigin()` (`Pan = (0,0)`, zoom kept), `ZoomToFit(Rect2D content,
   double margin = 40)` (largest zoom ≤ 1 showing the content, centred; a no-op for an empty size).
2. Core `Editing/DiagramBounds.Of(DiagramDocument)` → `Rect2D?`: the union of the shapes'
   `WorldAabb`, null when there is none. `DiagramSession` gains `Viewport`.
3. `AppSettings.ShowGrid` (`bool`, default `true`).
4. `DiagramCanvas`:
   - sets `Viewport.Size` when its bounds change; invalidates on `Viewport.Changed`;
   - renders the document under `Viewport.WorldToScreen` and passes `VisibleWorld` for culling;
   - `StyledProperty<bool> ShowGrid`: dots of 1.5 screen pixels in `GridDot` at world multiples of
     20; the spacing doubles until it is at least 10 screen pixels; drawn before the document;
   - wheel: `Ctrl` → `ZoomAt(pointer, Zoom × 1.1^delta.Y)`; plain → `PanBy(0, 48 × delta.Y)`;
     `Shift` → `PanBy(48 × delta.Y, 0)`; a horizontal wheel delta pans horizontally;
   - middle-button drag pans (pointer captured, `Hand` cursor).
5. Desktop `Services/ActiveSession` (singleton): `DiagramSession? Current` (set by
   `WorkspaceViewModel` whenever `ActiveTab` changes), `event EventHandler? CurrentChanged`, and
   `event EventHandler? StateChanged` relaying the current session's `Editor.Changed` and
   `Viewport.Changed`. Command ViewModels depend on it rather than on the workspace.
6. `ViewModels/ViewCommandsViewModel` (needs `ActiveSession`, `IConfig<AppSettings>`,
   `ISettingsWriter`): `ZoomInCommand`, `ZoomOutCommand`, `ResetZoomCommand`, `ZoomToFitCommand`,
   `GoToOriginCommand` (disabled without a session), `ToggleGridCommand`, `bool ShowGrid`.
7. `StatusBarViewModel` gains `ZoomText` ("100 %") and the zoom presets 50 %, 100 %, 200 % and Fit
   for a status-bar flyout (the sibling's `Button.statusItem` + `MenuFlyout` pattern).
8. `MainWindow`: *View* menu — Zoom In `Ctrl+OemPlus`, Zoom Out `Ctrl+OemMinus`, Reset Zoom
   `Ctrl+D0`, Zoom to Fit `Ctrl+D1`, Go to Origin `Ctrl+Home`, separator, Show Grid (check item).
   Key bindings for those, plus `Ctrl+Add` / `Ctrl+Subtract`. `DiagramView` binds `ShowGrid`.
9. Tests — Core `ViewportTests` (`ToWorld`/`ToScreen` are inverses; `ZoomAt` keeps the anchor; clamps
   at both ends; `PanBy` direction; `GoToOrigin`; `ZoomToFit` centres and never exceeds 100 %),
   `DiagramBoundsTests`. Desktop `ViewCommandsViewModelTests` (each command; the grid toggle saves),
   `ActiveSessionTests`, headless: a shape at world (0,0) is drawn at the expected pixel at zoom 2.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- With the sample open: `Ctrl`+wheel zooms around the pointer; wheel, `Shift`+wheel and middle-drag
  pan; the status bar shows the zoom percentage; Go to Origin, Reset Zoom and Zoom to Fit behave as
  specified; Show Grid toggles the dots and is remembered after a restart.
- Each tab keeps its own zoom and pan when switching tabs.

## PHASE03 — Selection, hit testing & undo

**Status:** DONE
**Branch:** `feature/feature-6af2-phase03-selection-undo`

### Steps

1. Core `Editing/DocumentEdits` — pure functions returning a new document (the same instance when
   nothing changes): `Add(doc, Shape)`, `ReplaceShape(doc, Shape)`, `Move(doc, IReadOnlySet<string>
   ids, double dx, double dy)` (unpinned shapes only, rounded), `Delete(doc, ids)` (the shapes, the
   selected connectors, and every connector attached to a deleted shape).
2. Core `Editing/HitTester`: `Shape? ShapeAt(DiagramDocument, Point2D world)` — the topmost shape
   whose box contains the point once the point is brought into the shape's local frame;
   `IReadOnlyList<string> ShapesIn(DiagramDocument, Rect2D world)` — shapes whose `WorldAabb`
   intersects the rectangle.
3. `DiagramEditor` gains:
   - selection: `ImmutableHashSet<string> Selection`, `Select(IEnumerable<string> ids)` (replaces),
     `ToggleSelection(string id)`, `ClearSelection()`, `SelectAll()`, `IReadOnlyList<Shape>
     SelectedShapes` (z-order); selection changes raise `Changed`, never touch history, and the
     selection is pruned to existing ids after every `Apply`, `Undo` and `Redo`;
   - previews: `BeginPreview()`, `Preview(Func<DiagramDocument, DiagramDocument> editFromBase)`
     (always applied to the document as it was at `BeginPreview`), `CommitPreview()` (one history
     entry, none if unchanged), `CancelPreview()`, `bool IsPreviewing`;
   - commands: `AddShape(Shape)` (on top, becomes the selection), `DeleteSelection()`,
     `MoveSelection(double dx, double dy)`.
4. `DiagramCanvas` draws, in screen space after the document, a 1-pixel `Accent` outline along the
   rotated box of every selected shape.
5. `ViewModels/EditCommandsViewModel` (needs `ActiveSession`): `UndoCommand`, `RedoCommand`,
   `DeleteCommand`, `SelectAllCommand`; each re-evaluates on `ActiveSession.StateChanged`.
6. `MainWindow`: *Edit* menu — Undo `Ctrl+Z`, Redo `Ctrl+Y`, separator, Delete `Delete`, Select All
   `Ctrl+A`. Key bindings for `Ctrl+Z`, `Ctrl+Y`, `Ctrl+Shift+Z` (redo) and `Ctrl+A`; `Delete` is
   shown as a gesture only — the canvas handles the key in PHASE04. `StatusBarViewModel` gains
   `SelectionText` ("3 selected", empty for none).
7. Tests — Core `DocumentEditsTests` (move skips pinned and rounds; delete cascades to attached
   connectors; no-ops return the same instance), `HitTesterTests` (z-order; a shape rotated 45°;
   a miss; `ShapesIn`), `DiagramEditorSelectionTests` (select/toggle/clear/all; pruning after undo;
   selection changes add no history), `DiagramEditorPreviewTests` (several previews then commit =
   one undo step; cancel restores; commit of an unchanged preview adds nothing). Desktop
   `EditCommandsViewModelTests` (enabled states; each command).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- With the sample open: Select All outlines every shape and the status bar counts them; Delete
  removes them and marks the tab dirty; Undo brings them back and, back at the saved state, the
  dirty mark goes; Redo removes them again.

## PHASE04 — Pointer & keyboard interaction

**Status:** TODO
**Branch:** `feature/feature-6af2-phase04-pointer-keyboard`

### Steps

1. Core `Interaction/` inputs: `enum PointerButton { None, Left, Middle, Right }`, `[Flags] enum
   InputModifiers { None, Shift, Control, Alt }`, `PointerInput(Point2D Screen, PointerButton Button,
   InputModifiers Modifiers, int ClickCount)`, `enum NudgeDirection { Left, Up, Right, Down }`,
   `enum CursorKind { Arrow, Move, Hand, Cross, SizeWE, SizeNS, SizeNWSE, SizeNESW }`.
2. Core `Interaction/InteractionController(DiagramSession session)` (exposed as
   `DiagramSession.Interaction`): `OnPointerPressed`, `OnPointerMoved`, `OnPointerReleased`
   (`PointerInput`), `Cancel()`, `Nudge(NudgeDirection, InputModifiers)`, `bool IsPanKeyDown`;
   state for the canvas: `Rect2D? MarqueeScreen`, `CursorKind Cursor`, `event EventHandler?
   OverlayChanged`. Constants: `DragThreshold = 3` screen pixels; nudge steps 1 / 10 (`Shift`) /
   50 (`Control`). Behaviour:
   - middle press, or left press while `IsPanKeyDown` → pan until release (`Viewport.PanBy`);
   - left press on a shape: with `Shift` or `Control`, toggle it and stop; otherwise select it alone
     unless it is already selected; a move past the threshold starts a preview that moves the
     selection by the pointer's world delta from the press (`DocumentEdits.Move`); while `Shift` is
     held during the move the delta is constrained to its dominant axis; release commits;
   - left press on nothing: clear the selection unless `Shift`/`Control` is held, then rubber band;
     release selects the shapes in the rectangle (added to the selection with `Shift`/`Control`);
   - right press on an unselected shape selects it alone; on a selected shape or on nothing it
     changes nothing;
   - `Cancel()`: cancels the gesture in progress (restoring the document); when idle, clears the
     selection;
   - `Nudge`: `MoveSelection` by the step, one history entry per call;
   - `Cursor`: `Hand` while panning or `IsPanKeyDown`, `Move` over a selected unpinned shape,
     `Arrow` otherwise.
3. `DiagramCanvas`: `Focusable = true`; takes focus and captures the pointer on press; maps Avalonia
   pointer events (position relative to the canvas, button, `KeyModifiers`, `ClickCount`) to the
   controller; key handling when focused — arrows → `Nudge`, `Delete`/`Back` → `DeleteSelection`,
   `Escape` → `Cancel`, `Space` down/up → `IsPanKeyDown`; handled keys are marked handled. Draws the
   rubber band (`Accent` border, 12 % fill) and applies `Cursor`. Losing pointer capture cancels.
4. Tests — Core `InteractionControllerTests`, each driving a session over an
   `ApproximateTextMeasurer`: click selects; click on nothing clears; `Shift`+click toggles; drag
   moves and yields exactly one undo step; a 2-pixel drag moves nothing; a 100-pixel drag at zoom 2
   moves 50 units; `Shift` constrains to an axis; `Esc` mid-drag restores; dragging one of several
   selected shapes moves them all; pinned shapes stay; rubber band selects intersecting shapes and
   adds with `Shift`; middle-drag and `Space`-drag pan without changing the document; nudge steps
   per modifier; right-press rules. Headless `DiagramCanvasInputTests`: a simulated press-move-
   release on a shape moves it; `Delete` removes the selection.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- With the sample open: shapes are selected by click, `Shift`+click and rubber band; dragged
  (one `Ctrl+Z` undoes a whole drag; `Esc` aborts it); moved with the arrows by 1, 10 (`Shift`) and
  50 (`Ctrl`) units; deleted with `Delete`; `Space`+drag pans.

## PHASE05 — Resize & rotate handles

**Status:** TODO
**Branch:** `feature/feature-6af2-phase05-resize-rotate`

### Steps

1. Core `Editing/ShapeCapabilities`: `enum ResizeMode { Free, HorizontalOnly, Uniform }`,
   `ResizeMode GetResizeMode(Shape)` — `Free` for every shape today; later items return the others.
2. Core `Interaction/`: `enum HandleKind { TopLeft, Top, TopRight, Right, BottomRight, Bottom,
   BottomLeft, Left, Rotate }`, `HandlePosition(HandleKind Kind, Point2D Screen)`,
   `SelectionHandles.For(Shape, Viewport)` — the eight box handles on the rotated box (corners only
   for `Uniform`, `Left`/`Right` only for `HorizontalOnly`) and `Rotate` 24 screen pixels beyond the
   top-centre along the shape's own "up"; `HandleKind? HandleAt(handles, Point2D screen, double
   radius = 7)`.
3. Core `Editing/ResizeMath.Resize(Shape shape, HandleKind handle, Point2D worldPointer, bool
   keepAspect)` → `Rect2D` (the new unrotated bounds): un-rotate the pointer about the shape's centre;
   the edge or corner opposite the handle is the fixed anchor; an edge handle changes one dimension,
   a corner both; no dimension goes below `Shape.MinSize` and the box never flips; `keepAspect`
   (corners only, forced for `Uniform`) applies the larger of the two scale factors to both
   dimensions; finally re-centre so that the anchor keeps its **world** position under the shape's
   rotation; round.
4. Core `Editing/RotateMath`: `double AngleTo(Point2D center, Point2D worldPointer)` — 0° straight
   up, clockwise positive (`atan2(dx, −dy)`); `double Snap(double degrees, InputModifiers)` — 15° with
   `Shift`, else 5° with `Control`, else 1°; normalized to `[0, 360)`.
5. `InteractionController`: with exactly one shape selected and unpinned, the handles are hit-tested
   before anything else on a left press. A box handle starts a resize preview (`keepAspect` while
   `Shift` is held); `Rotate` starts a rotate preview (`Snap` with the current modifiers); release
   commits, `Cancel` restores. A double-click on `Rotate` sets the rotation to 0. `Cursor` follows
   the handle under the pointer (`SizeNWSE` for TopLeft/BottomRight, `SizeNESW` for the other
   corners, `SizeWE`/`SizeNS` for edges, `Cross` for `Rotate`). Exposes `IReadOnlyList<HandlePosition>
   Handles` (empty otherwise).
6. `DiagramEditor`: `RotateSelection(double deltaDegrees)` and `ResetRotation()` — every selected
   unpinned shape, each about its own centre.
7. `DiagramCanvas` draws the handles: 8-pixel squares filled with the canvas background and
   outlined in `Accent`; the rotate handle as a circle joined to the top-centre by a line.
8. `ViewModels/ArrangeCommandsViewModel` (needs `ActiveSession`): `RotateClockwiseCommand` (+90°),
   `RotateCounterClockwiseCommand` (−90°), `ResetRotationCommand`; enabled with a selected shape.
   `MainWindow`: *Arrange* menu — Rotate 90° Clockwise `Ctrl+R`, Rotate 90° Counter-clockwise, Reset
   Rotation `Ctrl+Shift+R`, with key bindings. `StatusBarViewModel.SelectionText` reads
   "{w} × {h} at {angle}°" for a single shape.
9. Tests — Core `ResizeMathTests` (each of the eight handles on an unrotated shape; the minimum
   size; no flip; at rotation 90° and 30° the opposite corner keeps its world position;
   `keepAspect`), `RotateMathTests` (the four cardinal directions; each snap; normalization),
   `SelectionHandlesTests` (count per `ResizeMode`; positions under rotation and zoom),
   `InteractionControllerHandleTests` (resize by a handle = one undo step; rotate with `Shift` lands
   on a multiple of 15; double-click on `Rotate` resets; no handles for two shapes or a pinned
   one), `DiagramEditorRotationTests`. Desktop `ArrangeCommandsViewModelTests`.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- A single selected shape shows eight resize handles and a rotate handle; resizing keeps the
  opposite side in place, also on a rotated shape; `Shift` keeps the aspect ratio.
- Rotation follows the pointer in whole degrees, in 15° steps with `Shift` and 5° steps with `Ctrl`;
  Reset Rotation (menu, `Ctrl+Shift+R`, or a double-click on the rotate handle) returns to 0°.
- Every resize, rotation and reset is one undo step.

## Out of scope

- Creating shapes, editing text, colours, alignment: `FEATURE-E5C5`.
- Connectors (`FEATURE-F434`), UML (`FEATURE-7569`), export (`FEATURE-D886`).
- Snap to grid, smart guides, rulers, group resize/rotate of a multi-selection, grouping, touch
  gestures and trackpad pinch-zoom, a minimap.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How shapes are drawn | A custom control and a Core renderer over `IDrawingSurface` | Screen, PNG and SVG cannot drift apart; hit testing and layout are testable | An `ItemsControl` of templated shape controls — a second renderer is still needed for SVG |
| Where pointer logic lives | A Core state machine fed plain inputs | Every gesture is a unit test | Logic in the control's code-behind, testable only through a headless window |
| What "origin" means | World (0,0) at the top-left of the view | Matches where a new diagram starts | Centring (0,0) — content would start in the middle of nowhere |
| A grid | Dot grid, toggleable, no snapping | Pan and zoom need a visual reference on an infinite canvas | No grid; a snapping grid (not requested) |
| Arrow-key increments | 1 / `Shift` 10 / `Ctrl` 50 | Two modifiers were asked for; values are constants in one place | Making them settings now |
| "Holding shift or enter" for rotation steps | `Shift` 15°, `Ctrl` 5° | `Enter` cannot be held during a drag in any usual UI; the next sentence of the draft pairs Ctrl with Shift | A literal `Enter` key |
| Multi-selection handles | None; single shape only | Unambiguous maths, half the work | Group bounding-box handles |
| Shortcut for Zoom to Fit / Go to Origin | `Ctrl+1` / `Ctrl+Home` | Free, layout-independent keys | `Ctrl+Shift+H` (draw.io's, not memorable) |
| Undo depth | 200 documents | Immutable snapshots share structure, so this is cheap | Unlimited |
