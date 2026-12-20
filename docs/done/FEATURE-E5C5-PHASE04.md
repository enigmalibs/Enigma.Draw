# FEATURE-E5C5-PHASE04 — Icon shapes & icon picker

## Summary

Diagrams can hold icons from the 1,512-glyph Phosphor set. The palette's *Icon…* button (end of
*Standard*) opens a picker in the content dialog — a search (case ignored, a space matching a
hyphen, at most 300 results shown with a "refine the search" summary), a weight and a grid of
icons — and adds the choice 64 × 64 in the middle of the view, selected. An icon shape resizes only
proportionally (corner handles only; typing a width or height in the inspector keeps the ratio),
rotates, takes a palette colour (default: the theme's text colour) and follows the theme. The
inspector shows a single icon's name, a *Change…* button and a weight box. A file naming an unknown
icon opens and draws a dashed placeholder box. The file format gains the `"icon"` type.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Model/{IconShape,IconWeight}.cs`
- `src/Enigma.Draw.Desktop/Services/{IIconPicker,IconPicker}.cs`, `ViewModels/IconPickerViewModel.cs`, `Views/IconPickerView.axaml(.cs)`
- Tests: `tests/Enigma.Draw.Core.UnitTests/{Serialization/IconShapeSerializationTests,Rendering/IconRenderingTests,Interaction/IconResizeTests}.cs`;
  `tests/Enigma.Draw.Desktop.UnitTests/{Infrastructure/FakeIconPicker,ViewModels/IconPickerViewModelTests,ViewModels/PaletteViewModelIconTests,Views/IconPickerViewTests}.cs`

Modified: `Directory.Packages.props`, `src/Enigma.Draw.Core/Enigma.Draw.Core.csproj`, `Core/Model/Shape.cs`,
`Core/Serialization/DiagramValidator.cs`, `Core/Rendering/DiagramRenderer.cs`, `Core/Editing/{ShapeCapabilities,DiagramEditor}.cs`,
`Desktop/ViewModels/{PaletteViewModel,InspectorViewModel}.cs`, `Desktop/Views/{PaletteView,InspectorView}.axaml`,
`Desktop/Extensions/ServiceCollectionExtensions.cs`, tests (`CompositionRootTests`, `PaletteViewModelTests`,
`PaletteViewTests`, `InspectorViewModelTests`, `InspectorViewTests`, `DiagramCanvasTests`),
`docs/file-format.md`, `docs/samples/shapes.edraw`, `docs/roadmap.md`, `docs/plan/FEATURE-E5C5.md`.

## Deviations & follow-ups

- *Change…* and the weight box go through a new `DiagramEditor.SetIcon` rather than `UpdateShape`:
  `UpdateShape` refuses pinned shapes (PHASE03), and changing the glyph moves nothing — like the
  colour and the text, it stays editable on a pinned shape.
- `DiagramEditor.AddCentred(Shape, Point2D)` was added (new id, centred, cascading like
  `AddFromTemplate`, which now uses it) for the palette's icons.
- The validator also resets an undefined `weight` value to `regular`.
- `PaletteCategoryViewModel` gained `IconButton` and `Entries` (shapes, then the button), so the
  button sits in the category's grid.
- `IconPicker` (the dialog wiring) is covered only by the composition-root test; its view and
  view-model have their own tests. Manual checks were not performed in this unattended run.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Typing one side of an icon in the inspector | The other side follows, keeping the ratio | "Resizes only proportionally" | Free width/height in the inspector |
| Picker entries | Parsed once from `PhosphorIconNames.All` with `TryParse` | Never assumes the enum's order | Casting the index to `PhosphorIcon` |
| Icon placement in the sample | Two icons (`lightbulb`, red duotone `heart`) on the third row | Free space; covers a coloured duotone | A new row |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors (one `AVLN5001` obsolete `Watermark` fixed
  with `PlaceholderText` before the run).
- `dotnet test --solution Enigma.Draw.slnx` — 476 passed, 0 failed (39 new). No fix cycle.
- Doc sweep: `docs/file-format.md` — the `icon` type, its properties, the icon weights and the
  validator's icon rule added.
