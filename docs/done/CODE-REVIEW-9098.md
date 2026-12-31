# CODE-REVIEW-9098 — [Low] Out-of-range values not kept

## Summary

A position or size typed in the inspector is now kept within the limits a file has: ±1,000,000 for a position,
100,000 for a side. Before, X = 5,000,000 was accepted, saved, and read back as 1,000,000. The inspector shows the
value actually used as soon as it is entered.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramEditorUpdateShapesTests.cs`

## Deviations & follow-ups

- Dragging, nudging or resizing with the pointer past the limits is not clamped, as the plan says. It takes a
  drag of a million units.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the limits live | They stay public on `DiagramValidator` | One definition, already documented there |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1095 passed (Core 740, Desktop 355).
- New: one theory with three cases, which compares the shape with what is read back after saving. All three
  failed without the fix.
