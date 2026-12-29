# FEATURE-3876-PHASE02 — Palette icons in full contrast

## Summary

The palette's shape and connector previews no longer look disabled. They were drawn in the canvas's
default outline gray (#6F737A light, #9DA0A8 dark) at 1.5 world units, which scaled down to a faint
hairline in a 40 px thumbnail. Now:

- `DiagramTheme.ForIcons()` gives a preview variant whose default outline and default connector take
  the theme's text colour. Fills and the other palette colours are unchanged. It is cached per theme.
- `DiagramRenderer.StrokeThickness` (init, default `ShapeStrokeThickness` 1.5) sets the width of every
  line it draws: outlines, details, the classifier box, connectors and their ends, and an unknown
  icon's box. UML separators stay at half of it.
- `ShapeThumbnail` / `ConnectorThumbnail` draw with the preview variant and a renderer whose lines are
  1.25 px on screen whatever the scale (`ShapeThumbnail.RendererFor(scale)`).

The canvas, PNG and SVG output are unchanged.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs`
- Modified: `src/Enigma.Draw.Core/Rendering/DiagramTheme.cs`
- Modified: `src/Enigma.Draw.Desktop/Controls/ShapeThumbnail.cs`
- Modified: `src/Enigma.Draw.Desktop/Controls/ConnectorThumbnail.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Rendering/DiagramRendererTests.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Rendering/DiagramThemeTests.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Controls/ShapeThumbnailContrastTests.cs`

## Deviations & follow-ups

- The shared static `ShapeThumbnail.Renderer` is replaced by `RendererFor(scale)`, which creates a
  renderer per paint. The renderer holds only the measurer and the width, so this is cheap.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How to give previews their own ink | A cached `ForIcons()` variant of the theme | One place; the renderer stays theme-agnostic |
| Line width in previews | 1.25 px on screen, through a renderer `StrokeThickness` | Constant weight at every thumbnail size, like the Phosphor icons around them |
| Pixel test thresholds | Light < 80, dark > 190, connector < 60 | Measured: new 44 / 214 / 30; the old colours at the new width give 123 / 153 / 80, and the old hairline 204 / 85 |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 953 passed, 0 failed. New: the preview variant in both
  themes (text-coloured defaults, the rest unchanged, cached); `StrokeThickness` reaches every line;
  headless pixel tests for a rectangle in light and dark and an arrow connector.
- The pixel tests were checked against the old rendering, which was restored temporarily and put back:
  with the old colours and the old width, both shape tests fail; with only the old colours, the
  connector test fails. Their limits were then tightened to catch each cause on its own. These were
  checks, not fix cycles: the first full run was green.
- Doc sweep: no prose document describes the palette's look or line widths; nothing to update.
