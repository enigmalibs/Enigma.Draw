# CODE-REVIEW-E937 — [Medium] ExportService does too much

## Summary

The export service had eight dependencies. It is now three classes: `ExportRenderer` takes the drawing from the
active diagram and turns it into SVG or an image, `ExportService` writes files, and `CopyService` fills the
clipboard. Behaviour is unchanged.

| Class | Dependencies |
|---|---|
| `ExportRenderer` | active session, theme, settings, PNG renderer |
| `ExportService` | renderer, file prompts, messages, status |
| `CopyService` | renderer, clipboard, status |

## Files/modules touched

- Created, in `src/Enigma.Draw.Desktop/Services/`: `ExportRenderer.cs`, `ExportDrawing.cs`, `ExportImage.cs`,
  `ICopyService.cs`, `CopyService.cs`
- Modified, in `src/Enigma.Draw.Desktop/`: `Services/ExportService.cs`, `Services/IExportService.cs`,
  `ViewModels/ExportCommandsViewModel.cs`, `Extensions/ServiceCollectionExtensions.cs`
- Modified, in `tests/Enigma.Draw.Desktop.UnitTests/`: `CompositionRootTests.cs`,
  `Services/ExportServiceSvgTests.cs`, `Services/ExportServicePngTests.cs`,
  `ViewModels/ExportCommandsViewModelTests.cs`

## Deviations & follow-ups

- Without an open document an export now says *Nothing to export*. The commands are disabled then, so the user
  never sees it.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1077 passed (Core 727, Desktop 350).
- The export tests changed only in how they build the services; no assertion changed. New: the two services in
  the composition test.
