# FEATURE-AEFA-PHASE04 — Thinner compartment separators

## Summary

The lines between a UML classifier's compartments are now drawn at
`DiagramRenderer.UmlSeparatorThickness` = half the outline's thickness (0.75 against 1.5), so the box
reads as one shape. The renderer is shared, so the canvas, PNG and SVG exports all get the thinner
lines.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Uml/UmlRenderingTests.cs`

## Deviations & follow-ups

- None. FEATURE-3876-PHASE02 makes the renderer's stroke width configurable for thumbnails; there
  the separators should stay at half of it.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 940 passed, 0 failed. New:
  `TheSeparators_AreHalfAsThickAsTheOutline` (recording surface: the outline at 1.5, both separators
  at 0.75) and `AnExportedClassifier_KeepsItsThinSeparators` (SVG carries both widths).
- No fix cycle.
- Doc sweep: `docs/file-format.md` says "a line separates the compartments", which is still true;
  nothing to update.
