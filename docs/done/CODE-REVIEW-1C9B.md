# CODE-REVIEW-1C9B — [Medium] PNG encoding blocks the window

## Summary

A PNG export compresses and writes the image on the thread pool. The window used to stop responding meanwhile:
0.4 s for 21 megapixels in a Debug build, longer on a slow drive. Only the drawing still runs on the UI thread,
where Avalonia needs it.

## Files/modules touched

- Modified, in `src/Enigma.Draw.Desktop/Services/`: `ExportImage.cs`, `ExportService.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Services/ExportImageTests.cs`

## Deviations & follow-ups

- Closing the application during an export can now leave the export unfinished: the previous file stays, and a
  hidden `.tmp` file may remain beside it.
- Copying as PNG is unchanged; there the platform compresses the image.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1081 passed (Core 727, Desktop 354).
- New: `Save_CompressesAndWrites_AwayFromTheUiThread`, which fails when the image is saved directly.
