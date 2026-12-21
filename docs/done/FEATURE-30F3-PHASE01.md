# FEATURE-30F3-PHASE01 — Font model, rendering & file format

## Summary

A geometric shape's text (text shapes and text in shapes) now carries its own font:
- `GeometricShape.FontSize` (world units; default 13, the size used until now; clamped to 4–400 on
  load) and `GeometricShape.FontFamily` (`null` = the default font, Inter).
- `TextStyle` gains `FontFamily`. `DiagramRenderer.TextStyleOf(shape)` feeds both into the shape's
  text, so it wraps and centres at its own size.
- On screen and in PNG, `AvaloniaTextMeasurer.TypefaceOf` uses the family. Families are cached, and
  a missing one falls back to the default font.
- In SVG, the family is written quoted (CSS-escaped, then XML-escaped) ahead of the existing stack.
- The inline editor opens at the shape's size (× zoom) and family. Any other text goes back to the
  theme font.
- The file format stays version 1:
  - `fontSize` is written for every geometric shape, as every other property is;
  - `fontFamily` is written only when set;
  - files without them load as before.

## Files/modules touched

Modified:
- `src/Enigma.Draw.Core/Model/GeometricShape.cs`
- `src/Enigma.Draw.Core/Rendering/{TextStyle,DiagramRenderer}.cs`
- `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`
- `src/Enigma.Draw.Core/Export/SvgDrawingSurface.cs`
- `src/Enigma.Draw.Core/Interaction/TextEditing.cs`
- `src/Enigma.Draw.Desktop/Rendering/AvaloniaTextMeasurer.cs`
- `src/Enigma.Draw.Desktop/Views/DiagramView.axaml.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/{Export/SvgDrawingSurfaceTests,Interaction/TextEditingTests,Rendering/DiagramRendererTests}.cs`;
  `tests/Enigma.Draw.Core.UnitTests/Serialization/{DiagramSerializerTests,DiagramValidatorTests,TestDocuments}.cs`;
  `tests/Enigma.Draw.Desktop.UnitTests/{Rendering/AvaloniaTextMeasurerTests,Views/InlineEditorTests}.cs`
- `docs/file-format.md`, `docs/roadmap.md`, `docs/plan/FEATURE-30F3.md`

## Deviations & follow-ups

- **New helpers.**
  - `DiagramRenderer.TextStyleOf(GeometricShape)` is the single place that turns a shape into its
    text style; both the renderer and `TextEditing.FontOf` use it.
  - `AvaloniaTextMeasurer.FamilyOf(string?)` is public so the inline editor resolves families the
    same way.
- **Return type.** `TextEditing.FontOf` returns a `TextStyle` rather than a (size, family) pair.
  `FontSizeOf(part)` stays for the fixed-size parts.
- **`fontSize` in every new save.** Files saved from now on carry `"fontSize"` on every geometric
  shape. The `docs/file-format.md` example gained `"fontSize": 13` on each shape, because a test
  round-trips it byte for byte. The samples under `docs/samples/` were left untouched: they load with
  the default.
- **Manual check.** Not performed in this unattended run (PNG/SVG with an installed serif font).
  Headless tests cover the measurer, the editor and the SVG text.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Write `fontSize` when it is 13 | Always written | Every other shape property is written; `WhenWritingNull` is the house serializer rule | A custom ignore-when-default converter |
| Editor font when the shape has none | Clear the local value (theme font) | Leaves the editor exactly as before for default text | Setting `FontFamily.Default` explicitly |

## Build/test evidence

Baseline: see `docs/done/FEATURE-B2E9-PHASE01.md` (0 warnings, 798 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 882 passed, 0 failed. 19 new:
  - serializer round trip and defaults;
  - validator clamping (6 cases) and trimming (4 cases);
  - renderer style and wrapping;
  - SVG family escaping;
  - `TextEditing.FontOf`;
  - measurer size and family;
  - the inline editor's size and family.

  The byte-stable round trip now varies both properties.
- **1 fix cycle.** The first build failed in a new test: `Avalonia.Media` resolved against
  `Enigma.Avalonia`. It was fixed with `global::`.
- Doc sweep: `docs/file-format.md` — two rows in the *GeometricShape* table, and `fontSize` in the
  example.
