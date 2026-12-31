# CODE-REVIEW-2C72 — [Low] Very wide diagram fails as PNG

## Summary

A diagram wider or taller than 1.6 million units exports as PNG. Its scale used to be rounded down to 0, and an
image of 0 × 0 pixels cannot be made. Below a hundredth the scale is now rounded to the ten-thousandth, an image
has at least one pixel each way, and the status bar shows such a scale ("Exported at 0.0081×").

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Export/PngSizing.cs`, `src/Enigma.Draw.Desktop/Services/ExportImage.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Export/PngSizingTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/ExportServicePngTests.cs`

## Deviations & follow-ups

- The plan kept the exact scale below a hundredth. Pixel sizes are rounded up, so an exact scale can exceed the
  limits by one pixel; it is rounded down like the larger ones, with more decimals.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1099 passed (Core 743, Desktop 356).
- New: a theory of three sizes, which gave a scale of 0 before the fix, and an export of a diagram as wide as a
  file allows, read back from the PNG written.
