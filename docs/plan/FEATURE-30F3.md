# FEATURE-30F3 — Font size & family for shape text

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-30f3-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-21-creation-modes-fonts-selection

## Objective

The text of a text shape and the text inside a geometric shape get a **font size** and a **font
family**, stored in the file, drawn on the canvas and in every export, and edited in the inspector —
for one shape or for several at once.

## Context & constraints

- Today every shape text is set in `DiagramRenderer.ShapeFontSize` (13) with `FontFamily.Default`
  (Inter): `TextStyle(double FontSize, bool Bold, bool Italic, bool Underline)` carries no family.
- Text is measured by `ITextMeasurer` (`AvaloniaTextMeasurer` on screen, `ApproximateTextMeasurer` in
  tests/thumbnails) and drawn by `IDrawingSurface.DrawText` — `AvaloniaDrawingSurface` (screen, PNG)
  and `SvgDrawingSurface` (SVG, writes `font-family` = the Inter stack).
- The inline editor (`DiagramView.BeginEdit`) takes its font size from `TextEditing.FontSizeOf(part)`.
- File format v1 (`docs/file-format.md`): unknown properties are ignored when reading, so optional
  properties can be added without a version bump. `DiagramValidator` normalizes shapes on load.
- `FEATURE-F0D6` makes the inspector multi-shape aware; the font fields follow the same pattern.

## Decisions

| Decision | Rationale |
|---|---|
| Scope: `GeometricShape` (text shapes and text in shapes) | The draft's "text shapes or text in shapes"; UML classifiers lay out with fixed sizes |
| `fontSize`: number, world units (px at 100 %), default 13, clamped to [4, 400] | The current size as default; bounds keep a file from producing absurd layouts |
| `fontFamily`: string, omitted/`null` = the default font (Inter) | Old files and new shapes keep today's look; no noise in files |
| File format stays version 1 | Additive optional properties; older builds ignore them |
| Families offered: "Default (Inter)" then the installed system fonts, sorted | What a user expects of a font picker; a font missing on another machine falls back to the default |
| SVG writes the chosen family first, then the existing stack | The SVG stays readable where the font is missing |
| Size and family apply to every selected geometric shape, pinned ones included | They change no geometry, like the text |

## PHASE01 — Font model, rendering & file format

**Status:** DONE
**Branch:** `feature/feature-30f3-phase01-font-model-rendering`

### Steps

1. Model: `GeometricShape.FontSize` (`double`, default `DiagramRenderer.ShapeFontSize`) and
   `GeometricShape.FontFamily` (`string?`, default `null`); constants `MinFontSize = 4`,
   `MaxFontSize = 400`.
2. `TextStyle` gains `string? FontFamily = null` (last parameter). `DiagramRenderer.RenderShape` sets
   the shape text with `new TextStyle(shape.FontSize, FontFamily: shape.FontFamily)`.
3. `AvaloniaTextMeasurer.TypefaceOf`: the style's family when set, else `FontFamily.Default` (the
   cached layouts are keyed by the style, so they follow). `SvgDrawingSurface.DrawText`: the
   family, quoted and XML-escaped, before the stack.
4. `DiagramValidator`: a non-finite size → 13; clamp to [4, 400]; a blank family → `null`, others trimmed.
5. Inline editor: `TextEditing.FontOf(DiagramDocument, TextEditTarget)` returns the size and family of
   a shape text (the fixed sizes for the other parts); `DiagramView.BeginEdit` sets the editor's
   `FontSize` (× zoom) and `FontFamily` from it.
6. `docs/file-format.md`: the two properties in the *GeometricShape* table, with their default, range
   and fallback.
7. Tests — Core: serializer round-trip of both properties and of a shape without them (defaults);
   validator clamping/trimming; renderer passes the shape's size and family to `DrawText` (recording
   surface) and wraps by the bigger size; SVG output contains the family; `TextEditing.FontOf`.
   Desktop: `AvaloniaTextMeasurer` measures a larger size wider; `TypefaceOf` with a family.

### Acceptance criteria

- A file with `"fontSize": 24, "fontFamily": "DejaVu Serif"` on a shape draws its text at 24 in that
  font on the canvas, in PNG and in SVG; a file without them looks as before.
- Out-of-range sizes in a file are clamped on load.
- The inline editor edits the text at the shape's size and family.
- Build with 0 new warnings; all tests pass.

## PHASE02 — Font fields in the inspector

**Status:** TODO
**Branch:** `feature/feature-30f3-phase02-font-inspector-fields`

### Steps

1. `DiagramEditor.SetFontSize(double size)` and `SetFontFamily(string? family)`: every selected
   geometric shape, pinned ones included, as one undo step; size refused when not finite, clamped to
   [4, 400], rounded to two decimals; a blank family → `null`.
2. Desktop `Services/IFontCatalog` (`IReadOnlyList<string> Families`) with `SystemFontCatalog`
   (`FontManager.Current.SystemFonts` names, distinct, sorted, read once), registered as a singleton;
   a fake in the tests.
3. `InspectorViewModel` (takes `IFontCatalog`):
   - `ShowFont` = the selection is shapes only and all are geometric;
   - `FontSize` (`double?`, common value or `null`), written through `SetFontSize`;
   - `FontFamilies` (`FontFamilyChoice(string? Name, string DisplayName)` list: "Default (Inter)",
     then the catalog) and `FontFamily` (`FontFamilyChoice?`, the common choice or `null`), written
     through `SetFontFamily`.
4. `InspectorView.axaml`: a *Text* section shown on `ShowFont` — the multi-line text box (single
   shape only, as now), then `DoubleEditor` *Font size* (`Unit="px"`, `NullWhenEmpty="True"`,
   `PlaceholderText="Mixed"`) and a `ComboBox` *Font family* (each item in its own font); register the
   catalog in `ServiceCollectionExtensions`, update `CompositionRootTests`.
5. Tests — Core `DiagramEditorFontTests` (several shapes one undo step, pinned included, non-geometric
   ignored, clamping, blank family → default). Desktop `InspectorViewModelFontTests` (common/mixed
   values, setting applies to all, a UML or icon shape in the selection hides the fields, `null`
   write changes nothing), headless `InspectorViewTests` (fields visible for a text shape).

### Acceptance criteria

- Selecting one or several text/geometric shapes shows *Font size* and *Font family*; changing either
  restyles every selected shape at once, as one undo step; different values show empty / "Mixed".
- "Default (Inter)" returns a shape to the default font.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Fonts for UML classifiers and connector labels; bold/italic/underline, alignment and text colour;
  embedding fonts in SVG/PNG; auto-growing a shape to fit bigger text; typing a family not installed.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which texts get fonts | Geometric shapes (text shapes and shape text) | The draft names exactly these | UML and connector labels too (fixed layouts, scope creep) |
| Size unit and bounds | World units (px at 100 %), [4, 400], default 13 | Matches the rest of the geometry; today's size as default | Points; unbounded |
| How "default font" is stored | `fontFamily` omitted (`null`) | Old files unchanged; the app font may evolve | Writing `"Inter"` everywhere |
| Font list | Default + installed system fonts | What users expect; no bundled fonts to license | A fixed short list |
| File format version | Stays 1 | Optional properties, ignored by older readers | Bumping to 2 (would refuse old readers needlessly) |
| Pinned shapes | Restyled too | A font is not a place | Skipped like geometry |
