# FEATURE-7569-PHASE02 — Inline UML editing on the canvas

## Summary

A classifier is typed in place, without the mouse between rows.
- Double-click its name, a member or a literal to edit it. Double-click the empty part of a compartment to start a new row there.
- `Enter` opens a new row in the same compartment and `Tab` one in the other. An empty new row ends the entry.
- A member typed as an operation (`Save(): void`) moves to the operations, whatever compartment it was typed in.
- Clearing an existing member's text deletes it. `Esc` leaves it untouched.

Every commit goes through `DiagramEditor.UpdateClassifier`: one undo step, none when nothing changed, allowed even when the classifier is pinned. The box grows as rows are added, through PHASE01's normalization.

A selected classifier shows a "+" handle beside each member compartment. Pressing one opens a new row there.

`F2` edits a selected classifier's name. The inline editor is single-line and left-aligned for members (centred for the name), with a placeholder per part.

## Files/modules touched

Created:
- `tests/Enigma.Draw.Core.UnitTests/Uml/UmlTextEditingTests.cs`
- `tests/Enigma.Draw.Core.UnitTests/Interaction/UmlEditingControllerTests.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/Views/UmlInlineEditorTests.cs`

Modified:
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`
- `src/Enigma.Draw.Core/Interaction/{TextEditing,SelectionHandles,InteractionController}.cs`
- `src/Enigma.Draw.Desktop/Controls/DiagramCanvas.cs`
- `src/Enigma.Draw.Desktop/Views/DiagramView.axaml.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-7569.md`

## Deviations & follow-ups

- **Font size.** `TextEditing.FontSizeOf(part)` gives the editor's font size at 100 %: the row's size for UML parts, the label size for connectors, 13 for shape text. It replaces `DiagramView.EditorFontSize`, which only the view used.
- **Unchanged-edit check.** `UpdateClassifier` compares member lists item by item. A record's `Equals` compares `ImmutableList`s by reference, so a rebuilt but identical list must not count as a change.
- **Keyword row.** A double-click on the «keyword» row edits the name.
- **Rename.** An empty name is ignored, keeping the old one, but `Enter` still goes on to the first member compartment.
- **Handle hit test.** The "+" handles share the hit test of the resize handles (`SelectionHandles.HandleAt` over `Handles`). On hover they show the hand cursor.
- **Manual check.** Not performed in this unattended run. The acceptance walk-through is covered headlessly by `UmlInlineEditorTests` and in Core by `ANewClass_IsTypedWithoutTheMouse`.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where a member edited into the other kind goes | Appended to the end of the other list | The plan's rule. The user typed it as a new kind of member | Kept at the same index in the other list |
| Tab after the name | A new row in the first member part, like `Enter` | The name has no "other" compartment | Closing the editor |
| Add-handle size and hit radius | 16 px drawn; hit at the shared handle radius | Same reach as every other handle | A larger hit area |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 702 passed, 0 failed (19 new).
- One fix cycle: a controller test double-clicked the enumeration's name block instead of its empty literal compartment. Only the test point was corrected.
- Doc sweep: no document describes inline editing or handle kinds, so none was edited.
