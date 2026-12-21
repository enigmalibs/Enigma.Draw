# FEATURE-30F3-PHASE02 — Font fields in the inspector

## Summary

The inspector's *Text* section now shows whenever the selection is geometric shapes only, one or
several:
- The multi-line text box still shows for a single shape only.
- *Font size* is a `DoubleEditor` in px, showing "Mixed" when the shapes differ; an empty field
  changes nothing.
- *Font family* is a `ComboBox`: "Default (Inter)" first, then the installed families, each drawn in
  its own font; "Mixed" when the shapes differ.

A value set restyles every selected geometric shape, pinned ones included, as one undo step,
through:
- `DiagramEditor.SetFontSize`: clamped to 4–400 and rounded; a value that is not finite is refused;
- `DiagramEditor.SetFontFamily`: trimmed; a blank one means the default font.

"Default (Inter)" returns a shape to the default font. The families come from a new
`IFontCatalog`, implemented by `SystemFontCatalog` (`FontManager.Current.SystemFonts`, distinct,
sorted). It is registered as a singleton and read only when the list is first shown.

## Files/modules touched

Created:
- `src/Enigma.Draw.Desktop/Services/{IFontCatalog,SystemFontCatalog}.cs`
- `src/Enigma.Draw.Desktop/ViewModels/FontFamilyChoice.cs`
- `tests/Enigma.Draw.Core.UnitTests/Editing/DiagramEditorFontTests.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/FakeFontCatalog.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/InspectorViewModelFontTests.cs`

Modified:
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`
- `src/Enigma.Draw.Desktop/Extensions/ServiceCollectionExtensions.cs`
- `src/Enigma.Draw.Desktop/ViewModels/InspectorViewModel.cs`
- `src/Enigma.Draw.Desktop/Views/InspectorView.axaml`
- Tests:
  - `tests/Enigma.Draw.Desktop.UnitTests/CompositionRootTests.cs`;
  - `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/{InspectorViewModelConnectorTests,InspectorViewModelMultiTests,InspectorViewModelTests,UmlInspectorViewModelTests}.cs`,
    which gained the new constructor argument;
  - `tests/Enigma.Draw.Desktop.UnitTests/Views/InspectorViewTests.cs`.
- `docs/roadmap.md`, `docs/plan/FEATURE-30F3.md`

## Deviations & follow-ups

- **Lazy list.** `FontFamilies` is built on first access, not in the constructor, so resolving the
  view-model (composition-root tests, startup) never enumerates system fonts.
- **Families not installed here.** A family a shape uses but that is not installed on this machine
  is kept in the file and rendered with the default font. The combo box shows no selected item for
  it. Follow-up: offer it as a "(missing)" entry.
- **Manual check.** Not performed in this unattended run: the dropdown rendering each family in
  its own font. The headless test picks a family through the combo box.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A write while the fields are hidden | Ignored (guarded by `ShowFont`) | Same contract as the geometry fields | Restyling the geometric part of a mixed selection |
| Preview font of a choice | `FontFamilyChoice.Preview`, an Avalonia `FontFamily` | Compiled bindings need the typed value | A value converter |

## Build/test evidence

Baseline: see `docs/done/FEATURE-B2E9-PHASE01.md` (0 warnings, 798 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 898 passed, 0 failed. 16 new:
  - 6 editor font tests (one undo step with pinned shapes included, clamping, refusal,
    trimming/blank, no-op);
  - 8 inspector font tests (catalog order and laziness, shared and mixed values, one step per
    field, default choice, empty field, hidden for an icon or a classifier, snap-back);
  - 1 headless view test (fields shown for a text shape, picking a family restyles it);
  - 1 composition-root case (`IFontCatalog`).
- **1 fix cycle.** The font setters wrote while hidden (an icon or a classifier in the selection);
  they are now guarded by `ShowFont`.
- Doc sweep: no prose document describes the inspector.
