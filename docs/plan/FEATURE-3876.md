# FEATURE-3876 — Resizable panels & clearer palette icons

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-3876-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-21-uml-panels-connector-ends

## Objective

The shapes palette (left) and the inspector (right) can be **resized by dragging their inner border**,
and their widths are remembered; the palette's shape and connector icons are drawn in **full
contrast** instead of a thin gray that looks disabled.

## Context & constraints

- `MainWindow.axaml`: `ContentArea` is a `Grid` `Auto,*,Auto` holding `PaletteView`,
  `WorkspaceView`, `InspectorView`; the palette has a fixed `Width="208"` (right border), the
  inspector `Width="260"` (left border). Their visibility follows `View.ShowPalette` /
  `View.ShowInspector`, persisted in `AppSettings` through `ISettingsWriter`.
- `ShapeThumbnail` renders the prototype through `DiagramRenderer` scaled into 40×40: the default
  palette entry's outline is gray (`#6F737A` light, `#9DA0A8` dark) and its 1.5 stroke is scaled down
  to ~0.3–0.4 px — hence the "disabled" look. The text shape's "T" and the icon button's Phosphor
  icon are drawn in the foreground colour and look right. `ConnectorThumbnail` (palette, inspector,
  menus) uses `ConnectorStroke` with the same scaling.

## Decisions

| Decision | Rationale |
|---|---|
| A 6 px transparent strip over each panel's inner border, `SizeWestEast` cursor, accent line on hover and drag | The border itself is what the user drags; no extra gap in the layout |
| Widths persisted in `settings.json`: `PaletteWidth` 160–480 (default 208), `InspectorWidth` 200–560 (default 260) | Panel visibility is persisted the same way; bounds keep the panels usable |
| Saved once per drag (on release) | One write per gesture |
| A hidden panel hides its strip | Nothing to resize |
| Thumbnails drawn in the theme's text colour with a constant 1.25 px stroke, whatever the scale | Reads like the other icons (the "T", the Phosphor smiley) |
| Connector thumbnails get the same ink and stroke | The palette reads as one icon family |

## PHASE01 — Draggable panel borders

**Status:** DONE
**Branch:** `feature/feature-3876-phase01-draggable-panel-borders`

### Steps

1. `AppSettings`: `PaletteWidth` (`double`, 208, `[Range(160d, 480d)]`), `InspectorWidth` (`double`,
   260, `[Range(200d, 560d)]`), with the min/max/default as public constants.
2. `ViewCommandsViewModel`: `PaletteWidth` / `InspectorWidth` (get; set clamps to the range and
   notifies, not saved), `SavePanelWidthsAsync()` (writes the settings).
3. Desktop `Controls/PanelResizer` — a `Thumb`-based strip (or a `Thumb` styled in the window):
   `Width=6`, transparent background (hit-testable), `Cursor=SizeWestEast`, a 2 px accent line
   shown on `:pointerover` / `:pressed`. Its `DragDelta` changes the bound width (`+X` for the
   palette, `−X` for the inspector), `DragCompleted` saves.
4. `MainWindow.axaml`: each panel's `Width` bound to the view model; the strips placed in the panel's
   cell, aligned to its inner edge, `IsVisible` with the panel; the fixed widths removed from
   `PaletteView` / `InspectorView`.
5. Tests — Desktop: `ViewCommandsViewModelTests` (defaults from settings, clamping, save writes once);
   headless `MainWindowTests` (dragging a strip resizes the panel within its bounds; a hidden panel's
   strip is hidden); settings defaults test.

### Acceptance criteria

- Dragging the palette's right border or the inspector's left border resizes the panel live, within
  its bounds; the canvas takes the remaining width.
- The widths survive a restart; a hidden panel shows no strip.
- Build with 0 new warnings; all tests pass.

## PHASE02 — Palette icons in full contrast

**Status:** TODO
**Branch:** `feature/feature-3876-phase02-palette-icon-contrast`

### Steps

1. `DiagramRenderer`: `StrokeThickness` (init, world units, default `ShapeStrokeThickness`) used for
   every outline, detail, connector line and cap it strokes; UML separators keep half of it.
2. `DiagramTheme`: `ForIcons()` — a copy whose default palette entry's outline and whose
   `ConnectorStroke` are the theme's `Text` colour (cached per variant).
3. `ShapeThumbnail` / `ConnectorThumbnail`: draw with the icon theme and a renderer whose
   `StrokeThickness` is `1.25 / scale`, so the line is 1.25 px on screen.
4. Tests — Core: `DiagramTheme.ForIcons` colours, renderer `StrokeThickness` reaches the surface
   (recording surface). Desktop headless: a rectangle thumbnail's outline pixels are close to the
   theme's text colour in light and dark; a connector thumbnail likewise.

### Acceptance criteria

- Every palette shape and connector icon reads in the foreground colour with a crisp line, in light
  and dark themes; colours on the canvas and in exports are unchanged.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Resizing with the keyboard; resetting a width by double-click; collapsing a panel by dragging it
  shut; resizable heights; a redesigned palette.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Remember the widths | Yes, in `settings.json` | Panel visibility already is; a resize that resets every launch annoys | Session-only |
| Width bounds | Palette 160–480, inspector 200–560 | Narrower breaks their content; wider starves the canvas | Unbounded |
| Splitter design | A strip over the border, accent on hover | Exactly "draggable borders", no layout gap | `GridSplitter` columns (fights the `Auto` columns and hidden panels) |
| When to save | On release | One write per drag | Every move |
| Icon fix | Foreground ink, 1.25 px constant stroke | Matches the icons that already look right | A darker gray (still thin); thicker world strokes (wrong at other scales) |
| Connector thumbnails too | Yes | One icon family across palette, inspector and menus | Shapes only |
