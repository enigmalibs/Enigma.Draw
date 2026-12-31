# CODE-REVIEW-6D00 — [Medium] Failed export truncates the file

## Summary

SVG and PNG exports go through `AtomicFile`, as a saved diagram does: the new file is written beside the old one
and takes its place once it is complete. A full disk or a lost network drive leaves the previous export intact.
An export also keeps the permissions of the file it replaces, and refuses a read-only one.

## Files/modules touched

- Modified: `src/Enigma.Draw.Desktop/Services/ExportService.cs`
- Modified, in `tests/Enigma.Draw.Desktop.UnitTests/Services/`: `ExportServiceSvgTests.cs`,
  `ExportServicePngTests.cs`

## Deviations & follow-ups

- The planned test of a failing write is in `AtomicFileTests` (CODE-REVIEW-2F35). Here the tests check that the
  exports use it: a reader that has the old file open still reads all of it. They are skipped on Windows, which
  does not replace an open file.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1080 passed (Core 727, Desktop 353).
- New: `AnExistingFile_IsReplaced_NotOverwrittenInPlace`, for SVG and for PNG; both fail without the change.
