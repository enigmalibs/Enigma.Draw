# FEATURE-D886-PHASE02 — PNG export, copy as image & options

## Summary

A diagram, or the selection, exports as a PNG file and copies to the clipboard as an image
(*Copy as PNG*, `Ctrl+Shift+C`; the selection when there is one, else the whole diagram).
`PngRenderer` draws the export area — the same `DiagramExport.ContentBounds` as SVG — on a
`RenderTargetBitmap`:
- the size is `ceil(area × scale)` pixels at `96 × scale` DPI;
- the canvas colour is filled when the background is solid;
- the drawing goes through `AvaloniaDrawingSurface`, as on the canvas, without grid, selection or
  handles.

`PngSizing` keeps an image within 16,384 px per side and 64 megapixels: it takes the largest scale,
to the hundredth, that fits. The status bar then says "Exported at 1.63× — the diagram is too large
for 2×".

Three persisted settings, under *Settings → Export*, apply to both SVG and PNG:
- `ExportScale`: 1×–4×, default 2×;
- `ExportBackground`: Solid (default) or Transparent;
- `ExportTheme`: Same as App (default), Light or Dark.

The File, Edit, canvas, shape and connector menus gain the PNG entries beside the SVG ones.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Settings/{ExportBackground,ExportTheme}.cs`
- `src/Enigma.Draw.Core/Export/PngSizing.cs`
- `src/Enigma.Draw.Desktop/Rendering/PngRenderer.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Export/PngSizingTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/{Rendering/PngRendererTests,Services/ExportServicePngTests,ViewModels/SettingsMenuViewModelExportTests,Infrastructure/BitmapPixels}.cs`

Modified:
- `src/Enigma.Draw.Core/Settings/AppSettings.cs`
- `src/Enigma.Draw.Desktop/Services/{IClipboardService,ClipboardService,IExportService,ExportService}.cs`
- `src/Enigma.Draw.Desktop/ViewModels/{ExportCommandsViewModel,SettingsMenuViewModel}.cs`
- `src/Enigma.Draw.Desktop/Extensions/ServiceCollectionExtensions.cs`
- `src/Enigma.Draw.Desktop/Views/{MainWindow,DiagramView}.axaml`
- Tests: `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/FakeClipboardService.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/ExportServiceSvgTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/ExportCommandsViewModelTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-D886.md`

## Deviations & follow-ups

- **Saving the PNG.** `Bitmap.Save(string)` is obsolete in Avalonia 12.1, so the file is saved with
  `Save(path, PngBitmapEncoderOptions.Default)`.
- **Renderer.** The `DiagramRenderer` passed to `PngRenderer` is the session's.
- **Copy status.** A lowered copy says "Copied at …× — …", to match the export message.
- **Pixel tests.** `BitmapPixels` (test infrastructure) reads a bitmap's pixels through the
  documented `Bitmap.CopyPixels(ILockedFramebuffer)`.
- **Manual check.** Not performed in this unattended run: no paste into another application, no
  restart. Headless tests check that the written file has the PNG signature and size, that the
  clipboard receives a bitmap in the settings' theme and background, and that each setting is set
  and written. Settings persistence goes through the existing `ISettingsWriter`.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| When the export picker is shown for PNG | Before rendering | A cancelled export renders nothing | Rendering first, then asking |
| How a lowered scale is chosen | Largest hundredth that fits, after rounding the pixel sizes up | Fits the limits exactly; a readable status number | Halving until it fits |
| Menu labels of the scale choices | `1×` … `4×` | What the setting means, short | "100 %" … "400 %" |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 777 passed, 0 failed (20 new).
- One fix cycle: a `PngSizingTests` case meant to be under the limits (4096² at 4×) was over the
  area limit. Its data was corrected to 2000² at 4×, exactly 64 megapixels.
- Doc sweep: no document lists the settings or the menus, so none was edited.
