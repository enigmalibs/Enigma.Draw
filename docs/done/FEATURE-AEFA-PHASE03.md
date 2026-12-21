# FEATURE-AEFA-PHASE03 — Each + adds to its own compartment

## Summary

The compartment a row is typed in now decides what it is. The upper "+" (and *Add Attribute*)
always adds an attribute, the lower one (and *Add Operation*) an operation, whatever is typed. An
operation without a parameter list gets one after its name (`Save` → `Save()`,
`count: int` → `count(): int`). A row edited in place — on the canvas or in the inspector — is never
moved to the other compartment. `Enter` and `Tab` in rapid entry are unchanged: same compartment and
other compartment.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Uml/UmlMemberText.cs` (`AsOperation`)
- Modified: `src/Enigma.Draw.Core/Interaction/TextEditing.cs`
- Modified: `src/Enigma.Draw.Desktop/ViewModels/UmlInspectorViewModel.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Uml/UmlMemberTextTests.cs`
- Modified: `tests/Enigma.Draw.Core.UnitTests/Uml/UmlTextEditingTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/UmlInspectorViewModelTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/UmlInlineEditorTests.cs`

## Deviations & follow-ups

- Tests that asserted the old sorting by `(` were rewritten for the new rule:
  `ANewClass_IsTypedWithoutTheMouse` (now uses `Tab` to reach the operations),
  `AnAttributeEditedIntoAnOperation_MovesToTheOperations` → `AnAttributeEditedWithAParameterList_StaysAnAttribute`,
  the inspector's `AParameterList_MovesTheMember` →
  `AMember_StaysInItsCompartment_AndAnOperationKeepsAParameterList`, and the headless
  `EditingAMember_ThenEnter_ChangesIt_AndOpensANewRow`.
- `UmlMemberText.IsOperation` stays public (used by `AsOperation`); nothing sorts by it any more.
- An attribute typed with parentheses (`callback()`) stays an attribute, verbatim, as planned.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the parameter list goes when a type follows | Before the first `:`, the name trimmed | `count : int` reads `count(): int` |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 938 passed, 0 failed. New: `AsOperation` theory
  (5 cases), `TheOperationsPlus_AddsAnOperation_WhateverIsTyped` (3 cases),
  `TheAttributesPlus_AddsAnAttribute_EvenWithAParameterList`,
  `AnOperationEditedWithoutAParameterList_StaysAnOperation`, plus the four rewritten tests.
- **1 fix cycle**: the headless `UmlInlineEditorTests.EditingAMember_ThenEnter_ChangesIt_AndOpensANewRow`
  still typed an operation into a new attribute row; rewritten to reach the operations with `Tab`.
- Doc sweep: the in-app help ("in a class, Enter adds a row, Tab goes to the other compartment") is
  still accurate; `docs/file-format.md` does not describe entry; nothing to update.
