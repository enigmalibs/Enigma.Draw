# CODE-REVIEW-1471 — [Medium] Quadratic shape lookups

## Summary

Finding the shape a connector is attached to no longer goes through every shape. `ShapeIndex` makes a dictionary
of a document's shapes at the first question and keeps it as long as the list of shapes lives. The three
operations that change several shapes at once (`UpdateShapes`, the font changes, `SetCornerRadius`) do it in
one pass, through `DocumentEdits.ChangeShapes`.

Release build, one connector per shape, in milliseconds:

| Operation | Shapes | Before | After |
|---|---|---|---|
| Pointer move | 2,000 | 28 | 8 |
| Pointer move | 5,000 | 188 | 14 |
| Content bounds | 8,000 | 881 | 5 |
| `UpdateShapes` | 8,000 | 269 | 5 |
| `SetFontSize` | 8,000 | 274 | 5 |

## Files/modules touched

- Created: `src/Enigma.Draw.Core/Editing/ShapeIndex.cs`, `tests/Enigma.Draw.Core.UnitTests/Editing/ShapeIndexTests.cs`
- Modified: `src/Enigma.Draw.Core/Connectors/ConnectorGeometry.cs`,
  `src/Enigma.Draw.Core/Editing/DocumentEdits.cs`, `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Editing/DocumentEditsTests.cs`

## Deviations & follow-ups

- The lookups of a single edit still go through the list; they run once per command.
- The figures come from one run of a small program outside the repository, and vary by a few milliseconds.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1092 passed (Core 737, Desktop 355).
- New: two tests of the index, two of `ChangeShapes`. The hit test at 5,000 shapes is 13 times faster; the plan
  asked for five.
