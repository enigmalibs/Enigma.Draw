# FEATURE-AEFA-PHASE02 — Classifier font fields in inspector

## Summary

The inspector's *Text* section (font size and family) now shows for UML classifiers, alone or mixed
with geometric shapes. `DiagramEditor.SetFontSize` / `SetFontFamily` restyle the selected classifiers
too — pinned ones included, as one undo step — and each classifier re-sizes to its content through
`Apply`. Icons in the selection still hide the fields.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`
- Modified: `src/Enigma.Draw.Desktop/ViewModels/InspectorViewModel.cs`
- Modified: `src/Enigma.Draw.Desktop/Views/InspectorView.axaml`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramEditorFontTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/InspectorViewModelFontTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/InspectorViewTests.cs`

## Deviations & follow-ups

- The existing theory `AnIconOrAClassifier_InTheSelection_HidesTheFontFields` asserted the old
  behaviour; it is now `AnIcon_InTheSelection_HidesTheFontFields`, and two facts cover classifiers.
- With a geometric shape (default 13) and a classifier (default 12) selected, the size field shows
  "Mixed" until a size is typed — the planned behaviour.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the inspector reads a font of either kind | A private `FontOf(Shape)` returning `(Size, Family)` | One code path for the common value of both kinds |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 928 passed, 0 failed. New: Core
  `AClassifier_TakesTheFont_AndGrowsToFit_AsOneUndoStep`; Desktop `AClassifier_ShowsTheFontFields_AndTakesTheFont`,
  `AClassifierWithAGeometricShape_ShowsTheirCommonValues`, headless
  `AClassifier_ShowsTheFontFields_WithoutTheTextBox`.
- No fix cycle.
- Doc sweep: no prose document describes the inspector's fields; nothing to update.
