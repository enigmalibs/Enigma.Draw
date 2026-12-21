# FEATURE-6AF2-PHASE01 — Rendering pipeline & canvas control

## Summary

Every tab now shows its diagram. Core describes a diagram as calls on `IDrawingSurface` —
`DiagramRenderer` draws the thirteen geometric shapes (outlines from `ShapeGeometry`, rotation through
`ShapeBounds`, text wrapped by `TextWrapper` and centred) in the colours of `DiagramTheme.Light` /
`Dark`. The Desktop app paints it with `AvaloniaDrawingSurface` in a custom-drawn `DiagramCanvas`,
which repaints on every edit and on a theme switch. `docs/samples/shapes.edraw` holds one shape of
each kind.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Rendering/{ColorValue,StrokeDash,Stroke,TextStyle,ITextMeasurer,ApproximateTextMeasurer,PathData,PathBuilder,IDrawingSurface,DiagramTheme,ShapeGeometry,TextWrapper,DiagramRenderer}.cs`
- `src/Enigma.Draw.Core/Editing/ShapeBounds.cs`
- `src/Enigma.Draw.Desktop/Rendering/{AvaloniaTextMeasurer,AvaloniaDrawingSurface,DiagramThemes}.cs`, `Controls/DiagramCanvas.cs`, `Views/DiagramView.axaml(.cs)`
- `docs/samples/shapes.edraw`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Rendering/{RecordingSurface,ColorValueTests,PathDataTests,ShapeGeometryTests,ShapeBoundsTests,TextWrapperTests,DiagramThemeTests,DiagramRendererTests}.cs`;
  `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/RenderedFrame.cs`, `Rendering/AvaloniaTextMeasurerTests.cs`, `Controls/DiagramCanvasTests.cs`

Modified: `Core/Editing/DiagramSession.cs` (measurer + renderer), `Desktop/Services/DiagramSessionFactory.cs`,
`Desktop/Extensions/ServiceCollectionExtensions.cs`, `Desktop/Views/WorkspaceView.axaml`,
`tests/…Desktop.UnitTests.csproj` (copies the sample), `WorkspaceHarness.cs`, `DocumentTabViewModelTests.cs`,
`docs/roadmap.md`, `docs/plan/FEATURE-6AF2.md`.

## Deviations & follow-ups

- The surface's caches (brushes, pens, glyphs, text layouts) are static and shared between frames —
  a surface is made per `Render` call, so per-instance caches would be empty every frame. Each is
  emptied past 4096 entries; entries are never disposed, since a recorded frame may still hold one.
- `DiagramCanvas.DiagramTheme` is the theme property's name: `Theme` is taken by `StyledElement`.
- The canvas subscribes to its session's `Editor.Changed` only while attached to the visual tree.
- `DiagramTheme.ConnectorColor(ShapeColor)` and `ColorValue.ToRgbHex()`/`WithAlpha()` were added
  ahead of the connector and SVG phases.
- `RenderedFrame.At` returns `0xAARRGGBB` from the frame's pixel format: the headless Skia frame is
  RGBA here, where the sibling's helper assumed the bytes are only compared.
- The manual check (opening the sample, switching the theme) was not performed in this unattended
  run; the headless tests render the sample and both themes.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Dash lengths on screen | World units divided by the pen's thickness | Avalonia counts dashes in thicknesses; the plan fixes them in world units | Passing the pattern through unchanged |
| Culling on screen | The canvas's own bounds as the visible world until the viewport exists | PHASE02 replaces it with the viewport's rectangle | No culling |
| `ThemeVariant` with an inherited Dark variant | Treated as Dark | A custom variant derived from Dark should draw dark | Comparing to `Dark` only |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 229 passed, 0 failed (60 new). One fix cycle: the
  pixel reader's channel order.
- `grep -r Avalonia src/Enigma.Draw.Core --include=*.csproj` — no match; no `using Avalonia` in Core (two doc comments name it).
