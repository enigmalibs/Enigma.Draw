# FEATURE-E5C5 — Shapes, styling & arrangement

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-e5c5-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Make diagrams from scratch with the standard shapes:

1. a shape palette (Standard and Flowchart categories) and in-place text editing;
2. pastel colour styles and an inspector panel (text, colour, corner radius, position, size, angle);
3. align, space evenly, pin, bring to front / send to back;
4. icon shapes, picked from the 1,512 Phosphor icons;
5. cut / copy / paste / duplicate, and the context menus of the canvas and of shapes.

## Context & constraints

- Builds on `FEATURE-0407` and `FEATURE-6AF2`; their architecture rules and names apply
  (`DiagramEditor`, `DiagramSession`, `InteractionController`, `ActiveSession`, `DiagramRenderer`,
  `ShapeCapabilities`, the `DiagramTheme` palette).
- **Flow diagrams are not UML.** A flowchart is drawn with standard shapes; the palette offers them
  as a *Flowchart* category whose entries are ordinary `GeometricShape`s.
- **`MainWindowViewModel` is the binding root.** It exposes each sub-ViewModel as a property
  (`Workspace`, `StatusBar`, `Settings`, `View`, `Edit`, `Arrange`, and from this item `Palette` and
  `Inspector`) and holds no logic of its own; every one is a singleton from the container.
- Command ViewModels reach the document through `ActiveSession` and re-evaluate `CanExecute` on its
  `StateChanged`.
- Anything theme-coloured that is drawn outside the canvas (colour swatches, thumbnails) is a small
  custom `Control` that reads `DiagramThemes.From(ActualThemeVariant)` in `Render` and invalidates
  when the variant changes — the palette values exist once, in `DiagramTheme`.
- Icon names verified present in `Enigma.Icons.Phosphor` 1.0.0: `AlignLeft`,
  `AlignCenterHorizontal`, `AlignRight`, `AlignTop`, `AlignCenterVertical`, `AlignBottom`,
  `ArrowsOutLineHorizontal`, `ArrowsOutLineVertical`, `PushPin`, `Smiley`, `MagnifyingGlass`.
  Never call `Enum.Parse`/`ToString` on `PhosphorIcon`; use `PhosphorIconNames`.

### Shape catalog (`ShapeCatalog`)

| Key | Category | Display name | Prototype (`GeometricShape`) |
|---|---|---|---|
| `rectangle` | Standard | Rectangle | `Rectangle` 120×60 |
| `rounded-rectangle` | Standard | Rounded rectangle | `Rectangle` 120×60, `CornerRadius` 12 |
| `ellipse` | Standard | Ellipse | `Ellipse` 120×80 |
| `circle` | Standard | Circle | `Ellipse` 80×80 |
| `diamond` | Standard | Diamond | `Diamond` 100×80 |
| `triangle` | Standard | Triangle | `Triangle` 90×80 |
| `hexagon` | Standard | Hexagon | `Hexagon` 120×70 |
| `cylinder` | Standard | Cylinder | `Cylinder` 80×100 |
| `text` | Standard | Text | `Text` 100×30, `Text = "Text"` |
| `flow-process` | Flowchart | Process | `Rectangle` 120×60 |
| `flow-terminator` | Flowchart | Start / End | `Terminator` 120×50 |
| `flow-decision` | Flowchart | Decision | `Diamond` 120×80 |
| `flow-data` | Flowchart | Input / Output | `Parallelogram` 120×60 |
| `flow-document` | Flowchart | Document | `Document` 120×70 |
| `flow-predefined` | Flowchart | Predefined process | `PredefinedProcess` 120×60 |
| `flow-database` | Flowchart | Database | `Cylinder` 80×100 |
| `flow-preparation` | Flowchart | Preparation | `Hexagon` 120×60 |
| `flow-manual` | Flowchart | Manual operation | `Trapezoid` 120×60 |
| `flow-connector` | Flowchart | Connector | `Ellipse` 40×40 |

## Decisions

| Decision | Rationale |
|---|---|
| Palette on the left, inspector on the right, both toggleable and remembered | The layout of draw.io; the menu bar stays as the draft asks |
| A palette click adds the shape at the centre of the view and selects it; the context menu adds at the pointer | Simple and precise enough; drag-from-palette is a follow-up |
| Shape text: one centred, wrapped label per shape, 13 px; edited in place by double-click or `F2`; `Enter` commits, `Shift+Enter` breaks the line, `Esc` cancels | The draw.io gesture |
| Colours are the ten named palette entries, chosen from swatches; no free colour picker | "Pastel-ish colours" that stay legible in both themes need curated pairs |
| Inspector fields apply when they lose focus (or on `Enter`), each as one undo step | A keystroke-by-keystroke history is useless |
| "Pinned" is a position lock on a shape: it is not moved, resized or rotated, and it is the reference when aligning or distributing | The reading of the draft's "align pinned items" that gives pinning a use everywhere |
| Without a pinned shape, alignment is relative to the selection's bounding box | The common convention |
| Align and distribute use each shape's rotated bounding box | What the eye sees |
| Icon shapes keep a 1:1 aspect ratio and carry no text | A square glyph distorts otherwise; a Text shape labels it |
| Shapes travel on the clipboard as text: a JSON envelope `"format": "enigma-draw/clipboard"` | Works between tabs and between running instances with no platform-specific format |

## PHASE01 — Shape palette & inline text editing

**Status:** DONE
**Branch:** `feature/feature-e5c5-phase01-palette-text-editing`

### Steps

1. Core `Editing/`: `enum ShapeCategory { Standard, Flowchart, Uml }`, `ShapeTemplate(string Key,
   ShapeCategory Category, string DisplayName, Shape Prototype)` (prototype `Id` empty, `X = Y = 0`),
   `ShapeCatalog` — `All` (the table above, in that order), `ByCategory(ShapeCategory)`,
   `Shape Create(ShapeTemplate, Point2D center, string id)` (centred, rounded).
2. `DiagramEditor.AddFromTemplate(ShapeTemplate template, Point2D worldCenter)` → the new `Shape`:
   created through the catalog, shifted by (16, 16) as long as another shape has the same `X` and
   `Y`, then `AddShape`.
3. Core `Interaction/` text editing:
   - `enum TextEditPart { ShapeText }`, `record TextEditTarget(string ElementId, TextEditPart Part,
     int Index = -1, bool IsNew = false)`, `enum CommitReason { Enter, Tab, FocusLost }`;
   - `static TextEditing`: `string GetText(DiagramDocument, TextEditTarget)`, `Rect2D
     GetWorldBounds(DiagramSession, TextEditTarget)` (the shape's `WorldAabb`), `TextEditTarget?
     Commit(DiagramSession, TextEditTarget, string text, CommitReason)` — sets the shape's `Text`
     through `Apply` (no history entry when unchanged) and returns the next target to edit, always
     `null` for `ShapeText`;
   - `InteractionController`: `event EventHandler<TextEditTarget>? TextEditRequested`, raised by a
     left double-click on a `GeometricShape`; `bool RequestTextEdit()` raises it for a single
     selected `GeometricShape` (for `F2`).
4. `AppSettings.ShowPalette` (`bool`, default `true`).
5. Desktop `Controls/ShapeThumbnail : Control` — `StyledProperty<Shape?> Shape`; draws the shape
   scaled uniformly into its bounds (4 px padding) with a shared `DiagramRenderer` over an
   `ApproximateTextMeasurer`; a `GeometricShape` is drawn without its text, except `Kind == Text`,
   drawn as "T".
6. `ViewModels/PaletteViewModel` (needs `ActiveSession`): `IReadOnlyList<PaletteCategoryViewModel>
   Categories` (name + `IReadOnlyList<PaletteItemViewModel>`; this phase: Standard and Flowchart);
   `PaletteItemViewModel(ShapeTemplate Template, ICommand AddCommand)`; adding calls
   `AddFromTemplate(template, session.Viewport.VisibleWorld.Center)`; disabled without a session.
7. `Views/PaletteView.axaml` (`x:DataType="vm:PaletteViewModel"`): a 208-pixel panel on
   `EnigmaSurfaceBrush` with a right hairline; one `Expander` per category (expanded), an
   `ItemsControl` in a `WrapPanel` of 44×44 buttons, each a `ShapeThumbnail`, `Focusable="False"`,
   with the display name as `ToolTip.Tip` and `AutomationProperties.Name`.
8. `MainWindow.axaml`: the content area becomes a `Grid` — palette (`Auto`), workspace (`*`);
   *View → Shapes Panel* (check item bound to `View.ShowPalette`, saved like the grid setting).
9. `DiagramView`: over the canvas, a `Canvas` layer with a hidden `TextBox x:Name="InlineEditor"`
   (`AcceptsReturn="True"`, centred text). On `TextEditRequested`: place it over
   `Viewport.ToScreen(GetWorldBounds(...))` (at least 80×28), font size `13 × Zoom`, load `GetText`,
   select all, focus. `Enter` → `Commit(..., Enter)`; `Shift+Enter` → new line; `Escape` → close
   without committing; lost focus → `Commit(..., FocusLost)`; any `Viewport.Changed` while open →
   commit. After a commit that returns a target, edit that target; otherwise hide the editor and
   focus the canvas. `F2` on the canvas calls `RequestTextEdit()`.
10. Tests — Core `ShapeCatalogTests` (unique keys; every prototype at least `Shape.MinSize`; every
    `ShapeKind` except `Note` is offered), `DiagramEditorTemplateTests` (centred; the (16,16)
    cascade; the new shape is the selection; one undo step), `TextEditingTests` (commit changes the
    text; same text adds no history), controller test (double-click raises `TextEditRequested`;
    `RequestTextEdit` needs exactly one geometric shape). Desktop `PaletteViewModelTests`, headless
    `InlineEditorTests` (double-click, type, `Enter` → the shape's text changed; `Escape` → unchanged).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- In a new document, clicking a palette entry adds that shape in the middle of the view, selected;
  both categories show all their entries with a recognisable thumbnail and a tooltip.
- Double-click or `F2` edits a shape's text in place; `Enter` commits, `Esc` cancels; one `Ctrl+Z`
  undoes the edit.
- *View → Shapes Panel* hides and shows the palette and is remembered.

## PHASE02 — Colour styles & inspector panel

**Status:** TODO
**Branch:** `feature/feature-e5c5-phase02-colours-inspector`

### Steps

1. `DiagramEditor`: `SetColor(ShapeColor)` (every selected shape and connector),
   `UpdateShape(string id, Func<Shape, Shape> update)` (the result is rounded, its rotation
   normalized, and rejected — no change — when a size is below `Shape.MinSize` or a value is not
   finite), `SetText(string id, string text)`, `SetCornerRadius(double radius)` (selected
   rectangles, clamped to `[0, min(w,h)/2]`). Each is one history entry, none when nothing changes.
2. `AppSettings.ShowInspector` (`bool`, default `true`).
3. Desktop `Controls/ColorSwatch : Control` — `StyledProperty<ShapeColor> Color`,
   `StyledProperty<bool> IsCurrent`; a 20-pixel disc in the entry's fill with a 1.5 px ring in its
   stroke, plus an outer `Accent` ring when current.
4. `ViewModels/InspectorViewModel` (needs `ActiveSession`), refreshed on `CurrentChanged` and
   `StateChanged` behind a re-entrancy guard:
   - `bool HasSelection`, `bool IsSingleShape`, `bool IsMultipleShapes`, `string Heading`
     ("Rectangle", "3 shapes", "No selection");
   - `IReadOnlyList<ColorSwatchViewModel> Colors` — `ShapeColor Color`, `string Name`, `bool
     IsCurrent` (true when every selected element has it), `ICommand SelectCommand` (→ `SetColor`);
   - single shape only: `double? X`, `Y`, `Width`, `Height`, `Rotation` — a setter given a finite
     value calls `UpdateShape`, then the view-model re-reads the document (so a rejected value snaps
     back); `bool ShowText` + `string Text` (→ `SetText`) for a `GeometricShape`;
     `bool ShowCornerRadius` + `double? CornerRadius` (→ `SetCornerRadius`) for `Kind == Rectangle`.
5. `Views/InspectorView.axaml` (`x:DataType="vm:InspectorViewModel"`): a 260-pixel panel on
   `EnigmaSurfaceBrush` with a left hairline, scrollable; the heading; sections *Style* (swatches in
   a `WrapPanel` of flat buttons, colour name as tooltip and automation name), *Text*
   (`MultiLineTextEditor`), *Geometry* (`DoubleEditor`s titled X, Y, Width, Height with `Unit="px"`,
   Rotation with `Unit="°"`, Corner radius). Every editor binding uses
   `UpdateSourceTrigger=LostFocus`; code-behind: `Enter` in a single-line editor moves focus to the
   canvas, which commits the field. "No selection" shows a one-line hint instead of the sections.
6. `MainWindow.axaml`: third grid column (`Auto`) with the inspector; *View → Inspector Panel*.
7. Tests — Core `DiagramEditorStyleTests` (`SetColor` on a mixed selection is one undo step;
   `UpdateShape` rejects a too-small size and a NaN; corner-radius clamp; only rectangles change).
   Desktop `InspectorViewModelTests` (reflects the selection; setting `Width` changes the document
   and undoes in one step; an invalid width leaves it and the field snaps back; a swatch command
   recolours; `IsCurrent` for a uniform and a mixed selection; several shapes hide the single-shape
   fields), headless `ColorSwatchTests` (centre pixel = the theme's fill, in both variants).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Selecting shapes and clicking a swatch recolours them at once, fill and outline, in both themes.
- Editing X, Y, Width, Height, Rotation, Corner radius or Text in the inspector updates the canvas
  when the field loses focus or on `Enter`; moving or resizing on the canvas updates the fields.
- A rectangle's corner radius is configurable from 0 to half its shorter side.

## PHASE03 — Align, distribute, pin & z-order

**Status:** TODO
**Branch:** `feature/feature-e5c5-phase03-align-distribute-pin`

### Steps

1. Core `Editing/ArrangeOperations` — pure functions over `(DiagramDocument, IReadOnlySet<string>
   ids)`, using `ShapeBounds.WorldAabb`, returning the same instance when nothing moves:
   - `enum Alignment { Left, HorizontalCenter, Right, Top, VerticalCenter, Bottom }`;
     `Align(doc, ids, Alignment)`: needs at least two selected shapes and one unpinned. The reference
     rectangle is the union of the **pinned** selected shapes when there is one, else of all
     selected shapes. Each unpinned shape is translated so the named edge or centre of its box
     meets the reference's;
   - `enum DistributeAxis { Horizontal, Vertical }`; `Distribute(doc, ids, DistributeAxis)`: needs at
     least three selected shapes. Order them by box centre along the axis (ties by z-order). The
     first, the last and every pinned shape are fixed. For each run of unpinned shapes between two
     consecutive fixed shapes `A` and `B`: `gap = (B.min − A.max − Σ run sizes) / (run count + 1)`,
     and the run is laid out from `A.max + gap` with that gap (a negative gap overlaps evenly);
   - `BringToFront(doc, ids)` / `SendToBack(doc, ids)`: the selected shapes move to the end / start
     of `Shapes`, keeping their relative order;
   - `SetPinned(doc, ids, bool pinned)`.
2. `DiagramEditor`: `Align(Alignment)`, `Distribute(DistributeAxis)`, `BringToFront()`,
   `SendToBack()`, `TogglePinned()` (pins all selected shapes when any is unpinned, else unpins
   all). `UpdateShape`, `SetCornerRadius`, `RotateSelection` and `ResetRotation` skip pinned shapes.
3. `ArrangeCommandsViewModel` gains `AlignLeftCommand`, `AlignCenterCommand`, `AlignRightCommand`,
   `AlignTopCommand`, `AlignMiddleCommand`, `AlignBottomCommand` (≥ 2 shapes),
   `DistributeHorizontallyCommand`, `DistributeVerticallyCommand` (≥ 3), `BringToFrontCommand`,
   `SendToBackCommand`, `TogglePinCommand` (≥ 1), and `string PinHeader` ("Pin" / "Unpin").
4. `MainWindow` *Arrange* menu, above the rotation entries: Align ▸ (Left, Centre, Right, separator,
   Top, Middle, Bottom), Distribute ▸ (Horizontally, Vertically), separator, Bring to Front
   `Ctrl+Shift+F`, Send to Back `Ctrl+Shift+B`, separator, Pin/Unpin `Ctrl+L`; key bindings for the
   three shortcuts.
5. Inspector: section *Arrange* for several shapes — eight icon buttons (`ei:Icon` with the names
   listed in *Context*, tooltips and automation names "Align left" … "Distribute vertically") bound
   to the commands; a *Pinned* check box (single or several shapes) bound to `TogglePinCommand` with
   `IsChecked` = all selected pinned; the geometry editors are disabled for a pinned shape.
6. `DiagramCanvas`: the selection outline of a pinned shape is dashed, and a 12-pixel `PushPin`
   glyph (`PhosphorIconSet.Instance.GetGlyph(PhosphorIcon.PushPin, PhosphorWeight.Fill)
   .ToGeometry()`, cached) is drawn in `Accent` at the top-right of its bounding box.
7. Tests — Core `AlignTests` (each of the six modes without a pinned shape; with one pinned shape
   the others meet it and it does not move; with two pinned shapes the reference is their union;
   a shape rotated 45° aligns by its bounding box; one shape, or only pinned shapes, is a no-op),
   `DistributeTests` (equal gaps for 3 and 5 shapes on both axes; unequal sizes; a pinned shape in
   the middle splits the runs; fewer than three is a no-op), `ZOrderTests`, `PinTests`
   (`TogglePinned` both ways; pinned shapes ignore move, nudge, resize, rotate and inspector
   edits). Desktop `ArrangeCommandsViewModelTests` (enabled thresholds; one undo step each).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Align (six modes) and Distribute (two axes) work from the *Arrange* menu and the inspector, and
  are one undo step each.
- A pinned shape shows a pin badge and a dashed outline when selected, cannot be dragged, nudged,
  resized or rotated, and the rest of a selection aligns to it.
- Bring to Front and Send to Back change which overlapping shape is drawn — and clicked — first.

## PHASE04 — Icon shapes & icon picker

**Status:** TODO
**Branch:** `feature/feature-e5c5-phase04-icon-shapes`

### Steps

1. `Directory.Packages.props`: `Enigma.Icons.Phosphor` 1.0.0 (Core group, with a comment: path data
   for icon shapes, no Avalonia dependency); `Enigma.Draw.Core.csproj` references it.
2. Core `Model/`: `enum IconWeight { Thin, Light, Regular, Bold, Fill, Duotone }`;
   `sealed record IconShape : Shape` with `string Icon = "star"` (kebab-case Phosphor name) and
   `IconWeight Weight = IconWeight.Regular`; `[JsonDerivedType(typeof(IconShape), "icon")]` on
   `Shape`. `DiagramValidator`: a null or blank `Icon` becomes `"question"`; a name
   `PhosphorIconNames.TryParse` accepts is rewritten with `ToKebabCase`.
3. `DiagramRenderer`, `IconShape` case: look the glyph up with
   `PhosphorIconSet.Instance.TryGetGlyph(icon, weight name in lower case, out glyph)`. Found: push
   `CreateTranslation(−vb.X, −vb.Y) * CreateScale(w / vb.Width, h / vb.Height) * LocalToWorld(shape)`
   (`vb` = the glyph's view box), then `DrawSvgPath(layer.PathData, colour, layer.Opacity)` for every
   filled layer, pop. Colour: the theme's `Text` for `ShapeColor.Default`, else the entry's stroke.
   Not found: a dashed rectangle outline in that colour — never an exception.
4. `ShapeCapabilities.GetResizeMode` returns `Uniform` for an `IconShape`.
5. Desktop icon picker:
   - `record IconChoice(string Name, IconWeight Weight)`; `IIconPicker { Task<IconChoice?>
     PickAsync(IconChoice? current); }`; `IconPicker` shows `IconPickerView` in the content dialog
     (title "Choose an icon", primary "OK" enabled once an icon is selected, close "Cancel") and
     returns the choice only for `DialogResult.Primary`;
   - `IconPickerViewModel` (transient, created through a registered `Func<IconPickerViewModel>`):
     `string Search`, `PhosphorWeight Weight` (default `Regular`), `IReadOnlyList<PhosphorWeight>
     Weights`, `ObservableCollection<IconEntry> Results` (`IconEntry(PhosphorIcon Kind, string
     Name)`, built from `PhosphorIconNames.All` by index), `IconEntry? Selected`, `string
     ResultSummary`. The filter is a case-insensitive "contains" on the kebab name, a space in the
     search matching a hyphen; at most 300 results are shown and the summary says so
     ("Showing 300 of 1,512 — refine the search");
   - `Views/IconPickerView.axaml`: search box, weight `ComboBox`, a `ListBox` (460×360, `WrapPanel`
     items panel) of 40×40 items each an `ei:Icon Kind="{Binding Kind}"` at size 24 with the name as
     tooltip and automation name, the weight bound from the view-model; the summary line.
6. `PaletteViewModel.AddIconCommand` (`AsyncRelayCommand`): picks, then adds a 64×64 `IconShape` at
   the centre of the view. `PaletteView`: an "Icon…" button (`ei:Icon Kind="Smiley"`) at the end of
   the Standard category.
7. Inspector, single `IconShape`: the icon's name, a *Change…* button (`ChangeIconCommand` → picker
   → `UpdateShape`), and a weight `ComboBox`.
8. `docs/file-format.md`: the `"icon"` type. `docs/samples/shapes.edraw`: two icon shapes.
9. Tests — Core `IconShapeSerializationTests` (round trip; the discriminator; validator rules),
   `IconRenderingTests` (a known icon yields `DrawSvgPath` calls under a scale of `w/256`; an
   unknown name yields the placeholder; `Duotone` yields two calls, one with opacity < 1),
   `ResizeMath` keeps a 1:1 icon square from every corner. Desktop `IconPickerViewModelTests`
   (empty search → 300 shown of 1,512; "arrow" → every result contains it; "arrow right" matches
   `arrow-right`; no match → empty), `PaletteViewModelIconTests` with a `FakeIconPicker` (cancel adds
   nothing; a choice adds one selected `IconShape`).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- *Icon…* opens a searchable picker; choosing one adds it to the canvas; it resizes only
  proportionally, rotates, takes a palette colour and follows the theme.
- A file naming an unknown icon opens, showing a placeholder box.

## PHASE05 — Clipboard & context menus

**Status:** TODO
**Branch:** `feature/feature-e5c5-phase05-clipboard-context-menus`

### Steps

1. Core `Editing/DiagramFragment`:
   - `DiagramDocument Extract(DiagramDocument doc, IReadOnlySet<string> ids)`: the selected shapes
     in z-order, plus every connector that is selected or has both ends on selected shapes; a
     connector with an end on a shape left out is omitted (revisited in `FEATURE-F434` PHASE02);
   - `(DiagramDocument Document, ImmutableHashSet<string> NewIds) Paste(DiagramDocument target,
     DiagramDocument fragment, Point2D offset, Func<string> newId)`: every element gets a new id;
     shapes are appended on top, translated; connector ends are remapped to the new shape ids and
     free points translated.
2. Core `Editing/DiagramClipboard`: `const string FormatName = "enigma-draw/clipboard"`;
   `string Serialize(DiagramDocument fragment)` (the document JSON with that `format`);
   `bool TryParse(string? text, out DiagramDocument fragment)` — false, never an exception, for
   null, text over 32 MiB, non-JSON, another `format`, a higher `version` or an empty fragment; the
   result goes through `DiagramValidator.Normalize`.
3. `DiagramEditor`: `string? CopySelection()` (null when nothing is selected), `string?
   CutSelection()` (copy, then delete, one history entry), `bool Paste(string text, Point2D?
   worldCenter = null)` — at `worldCenter` the fragment's bounding box is centred on it; otherwise
   the offset is (20, 20) times the number of consecutive pastes of the same text; the pasted
   elements become the selection; `DuplicateSelection()` (extract + paste at (20, 20), no
   clipboard).
4. Desktop `IClipboardService` / `ClipboardService` — ported from the sibling's
   `src/Enigma.TextEditor.Desktop/Services/` (it has `Task SetTextAsync(string)` and a
   `SetClipboard(IClipboard?)` hand-over, called here from `App.RegisterHosts` with the window's
   clipboard) and extended with `Task<string?> TryGetTextAsync()`
   (`ClipboardExtensions.TryGetTextAsync`), which fails the way the ported `SetTextAsync` does:
   `InvalidOperationException` without a clipboard, and an `ExternalException` or
   `InvalidOperationException` from the platform is logged and rethrown. Registered in
   `AddShell()`; the test fake `FakeClipboardService` is ported and extended the same way.
5. `EditCommandsViewModel` gains `CutCommand`, `CopyCommand`, `PasteCommand`, `PasteHereCommand`
   (at `Interaction.LastContextPoint`), `DuplicateCommand`; a clipboard failure
   (`ExternalException`, `InvalidOperationException`) posts "The clipboard is not available" to
   `StatusMessages`; pasting something that is not a fragment posts "Nothing to paste".
   *Edit* menu: Cut `Ctrl+X`, Copy `Ctrl+C`, Paste `Ctrl+V`, Duplicate `Ctrl+D`, with key bindings.
6. Core context requests: `enum ContextTargetKind { Canvas, Shape, Connector }`,
   `ContextTarget(ContextTargetKind Kind, string? ElementId, Point2D World)`;
   `InteractionController`: `event EventHandler<ContextTarget>? ContextRequested`, raised on a right
   release that stayed within the drag threshold (after the right-press selection rule of
   `FEATURE-6AF2`); `Point2D? LastContextPoint`; `RequestContextMenu()` for the keyboard — the first
   selected shape at its centre, else the canvas at the centre of the view.
7. `PaletteItemViewModel` gains `ICommand AddHereCommand` (adds at `LastContextPoint`).
8. `DiagramView`: two `ContextMenu`s declared as resources with
   `x:DataType="vm:MainWindowViewModel"`; on `ContextRequested` the code-behind sets the menu's
   `DataContext` to the window's `MainWindowViewModel` and opens it on the canvas; the `Apps` key and
   `Shift+F10` call `RequestContextMenu()`.
   - **Canvas menu**: Paste (`Edit.PasteHereCommand`), Add Shape ▸ (one submenu per palette
     category, items from `Palette.Categories` bound to `AddHereCommand`), Select All, separator,
     Zoom In, Zoom Out, Reset Zoom, Zoom to Fit, Go to Origin.
   - **Shape menu**: Cut, Copy, Duplicate, Delete, separator, Edit Text (`F2`), Colour ▸ (the ten
     entries of `Inspector.Colors`, each with a `ColorSwatch` icon and its `SelectCommand`),
     separator, Bring to Front, Send to Back, Pin/Unpin (`Arrange.PinHeader`), Reset Rotation,
     separator, Align ▸, Distribute ▸. Each item shows its shortcut as `InputGesture`.
9. Tests — Core `DiagramFragmentTests` (extract keeps z-order and inner connectors, drops dangling
   ones; paste renews every id, remaps ends, offsets), `DiagramClipboardTests` (round trip; each
   rejected input), `DiagramEditorClipboardTests` (cut = one undo step; repeated paste cascades;
   paste at a point centres; duplicate selects the copies), controller tests (`ContextRequested`
   target kinds; no request after a right-drag; `RequestContextMenu`). Desktop
   `EditCommandsClipboardTests` with a `FakeClipboardService` (copy then paste in another session —
   the cross-tab case; failure messages), headless `ContextMenuTests` (a right-click on a shape
   opens the shape menu, on empty canvas the canvas menu).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- `Ctrl+C` / `Ctrl+X` / `Ctrl+V` / `Ctrl+D` copy, cut, paste and duplicate shapes, within a tab,
  across tabs and into a second running instance; pasted shapes are selected and offset.
- Right-clicking empty canvas offers Paste, Add Shape, Select All and the zoom/origin commands, and
  shapes added from it land under the pointer; right-clicking a shape offers the shape commands
  above and acts on the selection.

## Out of scope

- Connectors, their palette section and menu: `FEATURE-F434`. UML shapes: `FEATURE-7569`.
  "Copy as image" and export entries in the menus: `FEATURE-D886`.
- Dragging shapes from the palette, custom (non-palette) colours, per-shape font size / weight /
  alignment, bitmap image shapes, user-supplied SVG icons, grouping, snap and smart guides, a format
  painter, bring forward / send backward by one step.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Are flow diagrams UML? | No — a Flowchart palette category of standard shapes | Flowcharts predate UML; UML's own flow notation is the activity diagram | A separate flowchart shape family in the model |
| How colours are stored | A palette name per element, resolved per theme | Diagrams stay legible when the theme changes | Storing hex colours — a pastel fill chosen in Light is wrong in Dark |
| Where a new shape lands | Centre of the view (palette) or under the pointer (context menu) | No tool modes to explain | Click-then-drag-to-size tool; drag from the palette |
| "Align pinned items" | Pin = lock; pinned shapes are the alignment reference | One concept gives locking and "align to this one" | A transient "key object" picked per alignment (Illustrator style) |
| Distribute with pinned shapes | Pinned shapes are fixed; unpinned runs between fixed shapes are spaced evenly | Consistent with align; degrades to the usual rule without pins | Refusing to distribute when a pinned shape is selected |
| Inspector commit timing | On focus loss or `Enter` | One undo step per edit | Live per keystroke |
| Icon picker size | At most 300 results rendered | A non-virtualized wrap panel stays fast; a search narrows 1,512 names quickly | A virtualizing wrap layout written for the occasion |
| Clipboard format | JSON text envelope | Portable and testable | A custom platform data format |
