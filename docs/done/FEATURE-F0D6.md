# FEATURE-F0D6 — Edit several shapes in the inspector

## Summary

The inspector's *Geometry* section now shows whenever the selection holds shapes only, one or
several.
- X, Y, Width, Height, Rotation and Corner radius each show the value the selected shapes share.
- A value they do not share leaves the field empty, with the placeholder "Mixed".
- A value typed goes to every selected, unpinned shape, as one undo step. A pinned shape is skipped.
- An icon keeps its proportions.
- A value invalid for one shape (too narrow) leaves that shape alone and changes the others.
- An empty field (`NullWhenEmpty`) commits nothing, so tabbing through a mixed field changes nothing.
- *Corner radius* shows when a rectangle is among the shapes, and goes to the rectangles only.

Text, icon and UML stay single-shape sections. A selection mixing shapes and connectors still
shows the colours only.

## Files/modules touched

Created:
- `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramEditorUpdateShapesTests.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/InspectorViewModelMultiTests.cs`

Modified:
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`
- `src/Enigma.Draw.Desktop/ViewModels/InspectorViewModel.cs`
- `src/Enigma.Draw.Desktop/Views/InspectorView.axaml`
- Tests: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/InspectorViewModelTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Views/InspectorViewTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-F0D6.md`

## Deviations & follow-ups

- **`UpdateShape` delegates.** It now delegates to `UpdateShapes([id], …)`. Its contract (refuse
  invalid values, round, normalize the rotation, skip a pinned shape) is unchanged.
- **Test renamed.** The existing test `SeveralShapes_HideTheSingleShapeFields` now also checks that
  the geometry stays: it was renamed `…_ButKeepTheGeometry`, and it expects the shared width and a
  `null` rotation.
- **Manual check.** Not performed in this unattended run. The headless test covers the "Mixed"
  placeholder and the no-op on leaving an empty field.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| An invalid result for one shape among several | That shape stays, the others change | Typing a width too small for one shape should not block the rest | Refusing the whole edit |
| Equality for the "shared" value | Exact equality of the stored (rounded) values | Stored values are rounded to two decimals already | A tolerance |

## Build/test evidence

Baseline: see `docs/done/FEATURE-B2E9-PHASE01.md` (0 warnings, 798 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 858 passed, 0 failed. 14 new:
  - 5 `UpdateShapes` editor tests;
  - 8 multi-shape inspector tests (shared/mixed values, one undo step, empty field, rectangles only,
    pinned, icon proportions, mixed selection, snap-back);
  - 1 headless view test ("Mixed", and leaving an empty field commits nothing).
- No fix cycle.
- Doc sweep: no prose document describes the inspector.
