# FEATURE-D886 — Export & copy as image

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-d886-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Get diagrams out of the application:

1. export the whole diagram or the selection as **SVG**, and copy it as SVG text;
2. export as **PNG**, copy as an image to the clipboard, and three export settings (PNG scale,
   background, theme).

## Context & constraints

- Builds on every earlier item. The diagram is already described once, by `DiagramRenderer` over
  `IDrawingSurface`; export adds a second surface (SVG, in Core) and reuses the first
  (`AvaloniaDrawingSurface`) on a bitmap. Selection outlines, handles and the grid are drawn by the
  canvas, not the renderer, so they never appear in an export.
- "Selection" means `DiagramFragment.Extract(document, selection)`: the selected shapes and
  connectors, plus connectors between selected shapes; an end attached to an unselected shape is
  exported where it currently is.
- Avalonia 12.1.4 API names used here, read from the package's XML documentation:
  `Avalonia.Media.Imaging.RenderTargetBitmap` (`CreateDrawingContext()`, `Save(Stream)`),
  `Avalonia.Input.Platform.ClipboardExtensions.SetBitmapAsync(IClipboard, Bitmap)` and
  `SetTextAsync(IClipboard, string)`.
- The export area is the content's bounding box (rotated shapes, connector routes and labels)
  plus a margin of 16 units.

## Decisions

| Decision | Rationale |
|---|---|
| SVG is written by hand from the drawing calls — no SVG library | The surface has five operations; a dependency would be larger than the code |
| SVG text is real `<text>` with a font stack starting at Inter, positioned on its baseline | Editable and searchable in other tools; baseline placement is what every SVG renderer agrees on |
| Scope is chosen by the command: *Diagram* or *Selection*; "Copy as…" takes the selection when there is one, else the diagram | No dialog to click through for the common case |
| Three persisted settings: PNG scale 1×–4× (default 2×), background Solid (default) or Transparent, theme Same as app (default) / Light / Dark | A dark-theme diagram pasted on a white page needs the light rendition or a solid background; 2× is crisp on HiDPI |
| A PNG that would exceed 16,384 px on a side or 64 megapixels is scaled down and the user is told | A bounded allocation instead of an out-of-memory crash |
| Exported files are written directly (not atomically) | An export can simply be repeated |

## PHASE01 — SVG export & copy as SVG

**Status:** DONE
**Branch:** `feature/feature-d886-phase01-svg-export`

### Steps

1. Core `Export/DiagramExport`:
   - `Rect2D? ContentBounds(DiagramDocument, ITextMeasurer)` — `DiagramBounds.Of` extended by each
     connector label's box, inflated by 16; null for an empty document;
   - `DiagramDocument Scope(DiagramDocument, IReadOnlySet<string>? selection)` — the document
     itself for null or empty, else `DiagramFragment.Extract`.
2. Core `Export/SvgDrawingSurface : IDrawingSurface` writing into a `StringBuilder`; all numbers
   invariant culture with at most 2 decimals:
   - `PushTransform` → `<g transform="matrix(M11 M12 M21 M22 OffsetX OffsetY)">`, `PopTransform` →
     `</g>`;
   - `DrawPath` → `<path d="…" fill="…" stroke="…" stroke-width="…" stroke-linejoin="round"
     stroke-linecap="round" [stroke-dasharray="8 5" | "2 4"]/>`; a missing fill is `fill="none"`,
     a missing stroke omits the stroke attributes; a colour is `#RRGGBB` plus `fill-opacity` /
     `stroke-opacity` when its alpha is below 255;
   - `DrawSvgPath` → `<path d="…" fill="…" [fill-opacity="…"]/>`;
   - `DrawText` → `<text x="…" y="origin.Y + Baseline" font-family="Inter, 'Segoe UI', Helvetica,
     Arial, sans-serif" font-size="…" [font-weight="700"] [font-style="italic"]
     [text-decoration="underline"] fill="…" xml:space="preserve">` + the XML-escaped text.
3. Core `Export/SvgExporter.Export(DiagramDocument, DiagramTheme, ITextMeasurer, bool
   includeBackground)` → `string?` (null when there is nothing to export): an
   `<svg xmlns="http://www.w3.org/2000/svg" width height viewBox="x y w h">` root sized to
   `ContentBounds`, an optional background `<rect>` in the theme's `CanvasBackground`, then the
   diagram rendered through `DiagramRenderer`; LF line ends, a trailing newline.
4. Desktop `Services/IExportService` / `ExportService` (needs `ActiveSession`, `IFilePrompts`,
   `IClipboardService`, `IMessageService`, `StatusMessages`): `enum ExportScope { Diagram,
   Selection }`; `Task ExportSvgAsync(ExportScope)`, `Task CopySvgAsync()`. In this phase the theme
   is the application's actual variant and the background is included. Nothing to export → status
   message "Nothing to export". The file is written as UTF-8 without BOM; an `IOException` or
   `UnauthorizedAccessException` shows "Could not export {file name}"; success posts
   "Exported {path}"; copy posts "Copied as SVG", or "The clipboard is not available" when the
   clipboard service throws (`ExternalException`, `InvalidOperationException`).
5. `IFilePrompts.AskWhereToExportAsync(string suggestedName, string extension, string
   typeDisplayName)` — suggested name = the tab's title without its extension.
6. `ViewModels/ExportCommandsViewModel` (needs `IExportService`, `ActiveSession`; exposed as
   `MainWindowViewModel.Export`): `ExportDiagramSvgCommand`, `ExportSelectionSvgCommand` (enabled
   with a selection), `CopyAsSvgCommand` (enabled with a session).
7. Menus: *File → Export ▸* "Diagram as SVG…", "Selection as SVG…"; *Edit*: "Copy as SVG"; the
   canvas context menu gains *Export ▸* (the diagram entries) and the shape and connector menus
   "Copy as SVG" and *Export Selection ▸*.
8. Tests — Core `SvgDrawingSurfaceTests` (each call's element and attributes; dash arrays; alpha;
   text escaping of `< > & "`; nesting of push/pop), `SvgExporterTests` (the output parses with
   `XDocument`; `viewBox` equals the content bounds; one `<path>` per plain shape; a rotated shape
   sits in a `matrix` group; the background rect is optional; an empty document → null; icon and
   classifier documents export `<path>`/`<text>` with italic and underline where expected; exporting
   `docs/samples/*.edraw` yields well-formed SVG), `DiagramExportTests` (bounds margin; scope).
   Desktop `ExportServiceSvgTests` (writes the file into a `TempFolder` through a `FakeFilePrompts`;
   a cancelled picker writes nothing; copy puts SVG text on the `FakeClipboardService`; selection
   scope exports only the selection), `ExportCommandsViewModelTests`.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- *File → Export → Diagram as SVG…* writes a file that opens in a browser and matches the canvas —
  shapes, colours, rotation, connectors and their ends, labels, UML notation, icons.
- *Selection as SVG…* contains the selection only; *Copy as SVG* pastes as SVG markup in a text
  editor.

## PHASE02 — PNG export, copy as image & options

**Status:** TODO
**Branch:** `feature/feature-d886-phase02-png-export-options`

### Steps

1. Core `Settings/`: `enum ExportBackground { Solid, Transparent }`, `enum ExportTheme { SameAsApp,
   Light, Dark }`; `AppSettings` gains `int ExportScale` (`[Range(1, 4)]`, default 2),
   `ExportBackground ExportBackground` (default `Solid`), `ExportTheme ExportTheme` (default
   `SameAsApp`), each with `[EnumDataType]` where it applies.
2. Core `Export/PngSizing.Fit(Size2D content, double requestedScale)` → the scale to use: the
   requested one unless a side would exceed 16,384 pixels or the area 64,000,000 pixels, then the
   largest scale that fits.
3. Desktop `Rendering/PngRenderer` (singleton, needs nothing): `RenderTargetBitmap
   Render(DiagramDocument, DiagramRenderer, DiagramTheme, ITextMeasurer, bool includeBackground,
   double scale)` — size `ceil(bounds × scale)` pixels at `96 × scale` DPI; fills the background
   when asked; pushes a translation by `−bounds.TopLeft`; renders through `AvaloniaDrawingSurface`.
   Must run on the UI thread.
4. `IClipboardService.SetBitmapAsync(Bitmap)` (through `ClipboardExtensions.SetBitmapAsync`).
5. `ExportService`: `Task ExportPngAsync(ExportScope)`, `Task CopyPngAsync()`; both SVG and PNG now
   take the theme (`SameAsApp` → the application's actual variant), the background and, for PNG,
   the scale from `IConfig<AppSettings>`. When `PngSizing` lowered the scale, the status message
   says so ("Exported at 1.3× — the diagram is too large for 2×"). The bitmap is disposed after
   saving; after a copy it is kept until the next copy replaces it.
6. `ExportCommandsViewModel`: `ExportDiagramPngCommand`, `ExportSelectionPngCommand`,
   `CopyAsPngCommand`.
7. `SettingsMenuViewModel`: `ExportScaleChoices` (1×, 2×, 3×, 4×), `ExportBackgroundChoices`,
   `ExportThemeChoices` as `MenuChoice` lists, saved through `ISettingsWriter`.
8. Menus: *File → Export ▸* "Diagram as PNG…", "Diagram as SVG…", separator, "Selection as PNG…",
   "Selection as SVG…"; *Edit*: "Copy as PNG" `Ctrl+Shift+C`, "Copy as SVG"; the context menus get
   the PNG entries beside the SVG ones; *Settings → Export ▸* PNG Scale ▸, Background ▸, Theme ▸.
9. Tests — Core `PngSizingTests` (unchanged below the limits; reduced by side; reduced by area).
   Desktop, headless with Skia: `PngRendererTests` (pixel size = `ceil(bounds × scale)`; solid
   background → a corner pixel is the theme's canvas colour; transparent → alpha 0; the centre of a
   red rectangle is the theme's red fill; the Dark theme gives the dark values regardless of the
   application's variant), `ExportServicePngTests` (writes a file starting with the PNG signature;
   copy hands a bitmap to the `FakeClipboardService`; the three settings are honoured),
   `SettingsMenuViewModelExportTests` (each choice applies and saves).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Diagram and selection export to PNG at the chosen scale; the image matches the canvas without
  grid, selection outline or handles.
- *Copy as PNG* (`Ctrl+Shift+C`) pastes as an image into another application — the selection when
  there is one, else the whole diagram.
- *Settings → Export* changes scale, background and theme, and the choices survive a restart; a
  transparent PNG has a transparent background.

## Out of scope

- PDF, JPEG, WebP and embedded-font or text-as-outline SVG; exporting a chosen region or page;
  printing; export from the command line; embedding the diagram source in the exported file;
  importing SVG or draw.io files.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How SVG is produced | A Core `IDrawingSurface` writing SVG | Same renderer as the screen, testable without Avalonia, no dependency | Converting the Skia picture to SVG — text becomes outlines, and it pulls in a package |
| Export options UI | Settings menu radio groups | No dialog on every export; the sibling's `MenuChoice` pattern | An options dialog before each export |
| Default background and theme | Solid, same as the app | The export looks like the screen and is always legible | Transparent by default — a dark-theme diagram vanishes on a dark page and glares on a white one only if the theme also flips |
| Default PNG scale | 2× | Sharp on HiDPI screens and in documents | 1× |
| What "Copy as image" copies | The selection if any, else everything | Mirrors how copy works | Two separate commands |
| Oversized PNG | Scale down and say so | A result is better than a refusal | Failing with an error |
