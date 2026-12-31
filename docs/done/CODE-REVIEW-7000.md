# CODE-REVIEW-7000 — [Medium] Export failures are not logged

## Summary

A file export that fails now writes a warning with its exception to the log, as opening and saving do. The three
share `FileFailures`, which logs a failure and words it for the user.

## Files/modules touched

- Created: `src/Enigma.Draw.Desktop/Services/FileFailures.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/RecordingLogger.cs`
- Modified, in `src/Enigma.Draw.Desktop/`: `Services/DocumentFiles.cs`, `Services/ExportService.cs`,
  `Extensions/ServiceCollectionExtensions.cs`
- Modified, in `tests/Enigma.Draw.Desktop.UnitTests/`: `CompositionRootTests.cs`,
  `Infrastructure/WorkspaceHarness.cs`, `Services/DocumentFilesTests.cs`, `Services/ExportServiceSvgTests.cs`,
  `Services/ExportServicePngTests.cs`, `ViewModels/WorkspaceViewModelTests.cs`
- Modified: `docs/plan/CODE-REVIEW-7000.md`

## Deviations & follow-ups

- **The finding was partly wrong, and the plan was corrected.** It said that a failed copy or paste is not
  logged. `ClipboardService` logs those itself; nothing was changed there.
- The application no longer shows the system's own text for a failed export where it has a sentence of its own,
  such as the one about permissions.
- In the log, a failed open or save now carries the category `FileFailures` instead of `DocumentFiles`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A logger in `ExportService`, or a shared class | Shared | Opening, saving and exporting did the same two steps, and the service keeps four dependencies |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1078 passed (Core 727, Desktop 351).
- The failure tests of opening and exporting now also check the log entry.
