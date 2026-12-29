# FEATURE-D886-PHASE01 — SVG export & copy as SVG

## Summary

A diagram, or the selection, can be exported as an SVG file or copied to the clipboard as SVG
markup. The SVG is written by a new `SvgDrawingSurface` under the same `DiagramRenderer` the canvas
uses, so shapes, colours, rotation, connectors and their ends, labels, UML notation and icons match
the canvas:
- each shape is a `<path>`;
- a transform is a `<g transform="matrix(…)">`;
- text is real `<text>`, on its baseline, in the Inter font stack.

`DiagramExport` gives the area: the content bounds, including the connectors' label boxes, plus a
16-unit margin. It also gives the scope: the document, or `DiagramFragment.Extract` of the
selection. `SvgExporter` writes the root `<svg>` (viewBox = that area), the canvas background and
the diagram.

`ExportService` asks where to save, writes the file as UTF-8 without BOM, and reports success or
failure on the status bar or in an error dialog. Copy takes the selection, or the whole diagram
when nothing is selected.

Commands are on:
- *File → Export*;
- *Edit → Copy as SVG*;
- the canvas menu, under *Export*;
- the shape and connector menus, as *Copy as SVG* and *Export Selection*.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Export/{SvgDrawingSurface,DiagramExport,SvgExporter}.cs`
- `src/Enigma.Draw.Desktop/Services/{IExportService,ExportService}.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ExportCommandsViewModel.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Export/{SvgDrawingSurfaceTests,SvgExporterTests,DiagramExportTests}.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/ExportServiceSvgTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/ExportCommandsViewModelTests.cs`

Modified:
- `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs`
- `src/Enigma.Draw.Desktop/Services/{IFilePrompts,FilePrompts,ActiveSession,IThemeService,ThemeService}.cs`
- `src/Enigma.Draw.Desktop/ViewModels/{WorkspaceViewModel,MainWindowViewModel}.cs`
- `src/Enigma.Draw.Desktop/Extensions/ServiceCollectionExtensions.cs`
- `src/Enigma.Draw.Desktop/Views/{MainWindow,DiagramView}.axaml`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Enigma.Draw.Core.UnitTests.csproj` (links the samples),
  `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/{FakeFilePrompts,FakeThemeService}.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-D886.md`

## Deviations & follow-ups

- **Stroke caps.** The SVG uses the canvas pen: round joins, round caps only for dotted strokes,
  flat ends otherwise, and dashes in world units (`8 5`, `2 4`). The plan said round caps on every
  stroke, which would lengthen each dash by the stroke width.
- **Theme source.** The application's theme comes from a new `IThemeService.IsDark`. The service
  does not read `Application.Current` itself: that is UI-thread only, and PHASE02's theme setting
  needs the same source.
- **Suggested file name.** It comes from `ActiveSession.Title`. `WorkspaceViewModel` points it at
  the active tab's `Title` and reads it on each export, so a Save As is followed.
- **Label bounds.** `DiagramRenderer.LabelBounds` (internal) computes the label boxes from the
  positions the renderer draws them at, so the export area cannot drift from the drawing.
- **Manual check.** Not performed in this unattended run: no export was opened in a browser.
  Every export in the tests parses with `XDocument`, the three samples included.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| An XML declaration on the file | None | UTF-8 is XML's default; the same text serves the clipboard | `<?xml …?>` on files only |
| Export Diagram without a selection or document | Enabled with a document; "Nothing to export" when empty | The command's state follows the menu's other File commands | Disabled for an empty document |
| Where *Copy as SVG* sits in the shape and connector menus | Under *Copy* | Reads as a variant of Copy | A separate Export group |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 757 passed, 0 failed (33 new).
- One fix cycle. The service read the Avalonia theme off the UI thread, now taken from
  `IThemeService`. A sample test compared unrounded bounds with the 2-decimal viewBox. A label test
  checked the wrong axis.
- Doc sweep: no document describes export or the theme service, so none was edited.
