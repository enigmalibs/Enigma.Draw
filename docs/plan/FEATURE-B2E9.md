# FEATURE-B2E9 — Creation modes for shapes & connectors

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-b2e9-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-21-creation-modes-fonts-selection

## Objective

Make creating things on the canvas a deliberate, placed gesture:

1. a click on a palette shape no longer drops it in the middle of the view: it arms a **placement
   mode** — a semi-transparent ghost of the shape follows the pointer, and the next click on the
   canvas places it there;
2. a click on a connector kind in the palette (or a kind in a new *Add Connector* context-menu
   entry) arms a **connector creation mode**: the user drags from one shape to another to connect
   them;
3. the four connection handles that appear around a hovered shape become an **on/off setting**.

## Context & constraints

- Today `PaletteItemViewModel.AddCommand` calls `PaletteViewModel.Add` →
  `DiagramEditor.AddFromTemplate(template, viewport centre)`; the canvas context menu's *Add Shape*
  submenu uses `AddHereCommand` (at the right-click point) and stays as it is.
- Pointer input reaches `InteractionController` (Core, Avalonia-free) through `DiagramCanvas`; the
  controller already owns gestures (`Gesture` enum), hover state, `PreviewConnector`,
  `TargetShapeId`, `Cursor` and raises `OverlayChanged` for the canvas to repaint.
- Connector kinds in the palette (`ConnectorItemViewModel.SelectCommand`) currently set
  `DiagramSession.ActiveConnectorKind` (the kind of handle-drawn connectors) and convert the selected
  connectors; the palette marks the active kind (`IsActive` → `Classes.active`).
- Connection handles: `InteractionController.VisibleConnectionHandles`, `UpdateHover`,
  `StartConnecting`; drawn by `DiagramCanvas.DrawConnectionHandles`.
- Settings: `AppSettings` (persisted JSON, every property defaulted), written by `ISettingsWriter`;
  the grid toggle shows how a persisted flag reaches the canvas (`DiagramCanvas.ShowGrid` bound from
  the window's view model).
- The in-app reference `ShortcutCatalog` lists canvas gestures and must stay true.

## Decisions

| Decision | Rationale |
|---|---|
| The modes live in `InteractionController` (Core) | Every gesture there is testable without a window |
| A mode is single-shot: it ends after one shape placed / one connector created | Matches the draft ("the shape will be placed where he clicked"); one more click on the palette arms it again |
| `Esc`, a right-click, clicking the armed palette entry again, or switching tabs cancels a mode | The usual ways out; a right-click while armed opens no menu |
| The palette marks the armed entry (`Classes.active`) | Shows which mode is armed, as the connector kinds did |
| Ghost = the prototype centred on the pointer, drawn at 50 % opacity through the renderer | "Semi-transparent and following the mouse"; same drawing code as the real shape |
| A placed UML classifier opens its name for editing, as an added one did | Keeps the existing behaviour |
| Connector mode: press anywhere on a shape, drag, release on another shape; the source side is `Auto`, the target side snaps as for handle drags | "Drag from a shape to another"; reuses the connect gesture and its preview |
| Connector mode keeps the handle gesture's drop rules: empty canvas → free end; the source shape or a too-short drag → nothing, mode stays armed | One set of rules for both ways of drawing |
| A kind click no longer converts the selected connectors | The draft changes the meaning of the list; the inspector and the connector context menu still change kinds |
| The kind last armed is remembered (`ActiveConnectorKind`) for handle-drawn connectors; routing buttons unchanged | Handle connectors need a kind; the routing buttons are untouched by the draft |
| Setting: `AppSettings.ShowConnectionHandles` (default `true`), *Settings → Connection Handles* check item | "Configurable with an on/off setting"; on by default keeps today's behaviour for others |

## PHASE01 — Shape placement mode with ghost

**Status:** DONE
**Branch:** `feature/feature-b2e9-phase01-shape-placement-mode`

### Steps

1. `InteractionController`:
   - `Shape? PlacementPrototype { get; }` — the shape a click will add; `null` when not placing.
   - `Shape? PlacementGhost { get; }` — the prototype centred on the last pointer position over the
     canvas (a classifier sized with the session's measurer, `UmlClassifierLayout.Normalize`);
     `null` when not placing or while the pointer is outside the canvas.
   - `void BeginPlacement(Shape prototype)` — ignored during a gesture; arming the prototype already
     armed cancels instead (toggle); clears the hover, sets the `Cross` cursor, raises
     `ToolChanged` and `OverlayChanged`.
   - `void CancelTool()` — ends any armed mode (raises `ToolChanged`/`OverlayChanged` when one was armed).
   - `event EventHandler? ToolChanged`.
   - While placing and no gesture: a left press places — `Editor.AddCentred(prototype, world)` (one
     undo step, selected, cascades as before), then a classifier raises `TextEditRequested` for its
     name — and ends the mode; a right press ends the mode and asks for no context menu; middle and
     `Space` pans still work; moves update the ghost; no connection handles, selection handles or
     hover outline react.
   - `Cancel()` (`Esc`): when a mode is armed and no gesture is under way, ends the mode instead of
     clearing the selection. `OnPointerExited` hides the ghost.
2. `DiagramCanvas`: draws `PlacementGhost` after the document, through the renderer in world
   coordinates inside `context.PushOpacity(GhostOpacity)` (`GhostOpacity = 0.5`); when its `Session`
   changes, the previous session's mode is cancelled (`CancelTool`).
3. `PaletteViewModel`:
   - `PaletteItemViewModel` becomes an `ObservableObject` class with `PlaceCommand` (replaces
     `AddCommand`), `AddHereCommand` (unchanged) and `IsPlacing`;
   - `bool BeginPlacement(ShapeTemplate template)` replaces `Add` (returns `false` without a document);
   - the *Icon…* button: `PlaceIconCommand` (replaces `AddIconCommand`) picks an icon, then arms its
     placement (64 × 64); `PaletteIconButtonViewModel` gains `IsPlacing`;
   - observes the active session's `ToolChanged` to refresh `IsPlacing` (an entry is placing when
     `PlacementPrototype` is its template's prototype; the icon button when it is an `IconShape`).
4. `PaletteView.axaml`: bind `PlaceCommand`; `Classes.active="{Binding IsPlacing}"` on both button
   kinds, styled like the active connector item (`EnigmaSelectionBrush`).
5. `ShortcutCatalog` (Canvas): "Click a palette shape, then the canvas" → "Place the shape"; `Esc` →
   "Cancel, or clear the selection" stays true.
6. Tests — Core `InteractionControllerPlacementTests`: begin → ghost follows moves centred on the
   pointer; click places centred at the click, selected, one undo step, mode ended; classifier
   placement requests its name edit; `Esc` and right press cancel (no context request); toggling the
   same prototype cancels; pan with middle button keeps the mode; ghost hidden on exit; no connection
   handles while placing. Desktop: `PaletteViewModelTests` (place command arms placement, `IsPlacing`
   follows, clicking on the controller places at the point, disabled without a document),
   `PaletteViewModelIconTests` adapted, headless `DiagramCanvasTests` — a ghost is drawn
   semi-transparent at the pointer and nothing is added before the click.

### Acceptance criteria

- Clicking a palette shape adds nothing; a ghost at 50 % opacity follows the pointer over the canvas.
- The next left click on the canvas adds the shape centred there, selected, as one undo step; the mode ends.
- `Esc`, a right-click, re-clicking the armed palette entry or switching tabs cancels without adding.
- The armed palette entry is marked; the mark clears when the mode ends.
- The context menu's *Add Shape* still adds at the right-click point.
- Build with 0 new warnings; all tests pass.

## PHASE02 — Connector creation mode

**Status:** DONE
**Branch:** `feature/feature-b2e9-phase02-connector-creation-mode`

### Steps

1. `InteractionController`:
   - `ConnectorKind? ConnectorTool { get; }`; `void BeginConnectorTool(ConnectorKind kind)` — toggles
     like `BeginPlacement`, ends a placement mode, sets `ActiveConnectorKind` to the kind, raises
     `ToolChanged`; `CancelTool` ends it too.
   - While armed and no gesture: hovering a shape outlines it (`TargetShapeId`), the cursor is
     `Cross`; a left press on a shape starts the connect gesture from it with source side `Auto`;
     a left press elsewhere does nothing; right press cancels (no menu); connection handles hidden.
   - Release: same drop rules as the handle gesture (another shape → attached, snapped side or
     `Auto`; empty canvas → free end; source shape or shorter than `ConnectThreshold` → nothing).
     A connector created (kind = `ConnectorTool`, routing = `ActiveRouting`) is selected and ends the
     mode; otherwise the mode stays armed.
2. `PaletteViewModel` / `ConnectorItemViewModel`: `SelectCommand` → `StartCommand` (arms the tool;
   no longer converts the selected connectors); `IsActive` reflects the armed kind (`ConnectorTool`),
   not the remembered default. The routing buttons are unchanged. Update the expander's comment.
3. `DiagramView`: canvas menu gets `<MenuItem Header="Add _Connector" Tag="AddConnector" />` right
   after *Add Shape*; `FillMenus` fills it with a *Standard* and a *UML* group, one item per kind
   (`ConnectorThumbnail` icon, the kind's `StartCommand`).
4. `ShortcutCatalog` (Canvas): "Pick a connector, then drag between shapes" → "Connect two shapes".
5. Tests — Core `InteractionControllerConnectorToolTests`: drag shape → shape creates one connector of
   the armed kind and routing, selected, mode ended; drop on empty canvas → free end; drop on the
   source / short drag → nothing, still armed; press on empty canvas does nothing; hover outlines the
   shape; `Esc` cancels; no handles while armed; arming ends a placement. Desktop:
   `PaletteViewModelConnectorTests` adapted (start arms, does not convert, `IsActive` follows the
   tool), `PaletteViewTests` (nothing marked until armed), `ContextMenuTests` (*Add Connector* has
   two groups and twelve kinds; choosing one arms the tool).

### Acceptance criteria

- Clicking a connector kind (palette or *Add Connector*) arms a mode; dragging from a shape to
  another creates a connector of that kind and selects it; the mode ends.
- The selected connectors are not converted by a palette kind click.
- `Esc` / right-click cancel; the armed kind is marked in the palette only while armed.
- Build with 0 new warnings; all tests pass.

## PHASE03 — Connection handles on/off setting

**Status:** TODO
**Branch:** `feature/feature-b2e9-phase03-connection-handles-setting`

### Steps

1. `AppSettings.ShowConnectionHandles` (`bool`, default `true`).
2. `InteractionController.ConnectionHandlesEnabled` (default `true`): when `false`, no hovered shape,
   no visible connection handles, no connect gesture from a handle, no `Cross` cursor over a handle
   position; turning it off mid-hover clears the hover and raises `OverlayChanged`.
3. `DiagramCanvas.ShowConnectionHandles` styled property (default `true`), pushed into the session's
   controller when it changes and when a session is attached. `DiagramView` binds it to
   `Settings.ShowConnectionHandles` of the window's view model (`FallbackValue=True`).
4. `SettingsMenuViewModel`: `ShowConnectionHandles` (reads the settings) and
   `ToggleConnectionHandlesCommand` (flips, writes, raises `PropertyChanged`). `MainWindow.axaml`:
   *Settings → Connection _Handles* check item, after *Theme*.
5. `ShortcutCatalog`: the handle entry says it needs *Settings → Connection Handles*.
6. Tests — Core: disabled → no handles, a press where a handle would be selects/marquees instead.
   Desktop: `SettingsMenuViewModelTests` (toggle flips, writes, notifies), headless canvas test (the
   property reaches the controller), `AppSettingsTests` (default on; a file without the key loads on).

### Acceptance criteria

- *Settings → Connection Handles* unchecked: no dots appear around hovered shapes and dragging near
  a shape's edge does not draw a connector; the choice survives a restart.
- Connector creation mode (PHASE02) works whatever the setting.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Sticky (repeat) placement, drag-and-drop from the palette, grid snapping, keyboard-only placement
  (the context menu's *Add Shape* / *Add Connector* remain the keyboard path), a status-bar hint.
- Drawing a connector from a free point (the mode starts on a shape).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Single-shot or sticky modes | Single-shot | The draft describes one click placing one shape; simplest mental model | Sticky until `Esc` (surprising after one placement) |
| How a mode is cancelled | `Esc`, right-click, re-click of the armed entry, tab switch | The conventions of drawing tools | `Esc` only |
| What a connector-kind click does | Arms the creation mode; remembered as the handle kind; no conversion of the selection | The draft asks for the list to start a creation mode "like for shapes" | Keep converting the selection (side effect of a creation tool) |
| Where *Add Connector* sits in the context menu | A sibling item right under *Add Shape* | A connector is not a shape; keeps *Add Shape* about shapes | A *Connectors* group inside *Add Shape* |
| Drop on empty canvas in connector mode | Free end, like the handle gesture | One rule set for both gestures; free ends are supported | Cancel the connector |
| Setting location and default | *Settings → Connection Handles*, on | It is a preference; on keeps today's behaviour for other users | *View* menu; off by default |
| What the palette marks | The armed entry only | A single visual meaning for the highlight | Keep marking the default kind as well |
| Icon button | Picks an icon, then places it | Consistent with the other palette entries | Keep adding the icon in the middle |
