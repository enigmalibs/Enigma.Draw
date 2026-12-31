# CODE-REVIEW-3E87 — [Medium] Free connector ends unbounded

## Summary

A free connector end read from a file is held to ±1,000,000, like the position of a shape. A file that placed
one at 1e308 made the bounds of the diagram not a number: Zoom to Fit left the view blank, the SVG held
`Infinity`, and the PNG export failed.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`, `docs/file-format.md`,
  `tests/Enigma.Draw.Core.UnitTests/Serialization/DiagramValidatorTests.cs`

## Deviations & follow-ups

- The size such a diagram still has, up to 2,000,000 units, does not export as PNG before CODE-REVIEW-2C72.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1088 passed (Core 733, Desktop 355).
- New: `AFreeEndFarAway_IsClampedLikeAShape_AndTheDiagramStillFitsAndExports`.
