# FEATURE-7569-PHASE03 — UML palette & inspector editor

## Summary

The palette has a *UML* category: class, abstract class, interface, enumeration and note (the
`Note` kind, which no palette entry offered before). A classifier added from the palette or from the
canvas's *Add Shape* menu opens with its name in the inline editor.

The inspector has a *UML* section for a single selected classifier:
- its kind, *Abstract* (classes only) and name;
- its attributes and operations, or its literals. Each member row has a visibility box, the
  signature, toggles for "S" (static, underlined) and "A" (abstract, italic; operations only), and
  move up, move down and remove buttons;
- an add button under each list.

Every change is one undo step through `UpdateClassifier`. A signature edited to gain or lose its
`(` moves the member to the other list, as on the canvas. Rows are updated in place while their
counts are unchanged, so a field being typed in keeps its focus.

`UmlCommandsViewModel` (`MainWindowViewModel.Uml`) gives the shape menu *Add Attribute* and *Add
Operation*, or *Add Literal*, above *Edit Text*. Each opens the inline editor on a new row, through
the new `InteractionController.RequestNewRow`. The inspector heading names the classifier: *Class*,
*Abstract class*, *Interface* or *Enumeration*.

## Files/modules touched

Created:
- `src/Enigma.Draw.Desktop/ViewModels/{UmlInspectorViewModel,UmlCommandsViewModel}.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Uml/ShapeCatalogUmlTests.cs` and
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/{UmlInspectorViewModelTests,UmlCommandsViewModelTests,PaletteViewModelUmlTests}.cs`

Modified:
- `src/Enigma.Draw.Core/Editing/ShapeCatalog.cs`
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Desktop/ViewModels/{PaletteViewModel,InspectorViewModel,MainWindowViewModel}.cs`
- `src/Enigma.Draw.Desktop/Views/{InspectorView,DiagramView}.axaml`
- `src/Enigma.Draw.Desktop/Extensions/ServiceCollectionExtensions.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/ShapeCatalogTests.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Uml/UmlSerializationTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/PaletteViewModelTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Views/{PaletteViewTests,ContextMenuTests,InspectorViewTests}.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-7569.md`

## Deviations & follow-ups

- **Inspector ownership.** `UmlInspectorViewModel` is created by `InspectorViewModel`, as part of
  it, and is not registered on its own.
- **Visibility symbols.** The visibility box shows the symbols the diagram draws (`+ - # ~`, then a
  blank). The plan wrote the second one as a typographic minus.
- **Row layout.** A member row takes two lines (visibility and signature, then the toggles and row
  buttons). Seven controls do not fit one 232-pixel line.
- **Empty fields.** An empty signature, literal or name is refused and snaps back; *Remove* deletes.
- **`RequestNewRow` reach.** It also serves the commands. The "+" handles keep their own path,
  because they act on the shape under the press.
- **Existing tests updated.** Tests that counted the palette's categories and entries were updated
  for the new category. `EveryKindButNote_IsOffered` became `EveryKind_IsOffered`.
- **Manual check.** Not performed in this unattended run. Headless tests cover the inspector rows
  and the add button. A Core test covers building a full class diagram, saving it and reopening it
  unchanged.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the signature box treats `{static}` or `+` typed into it | Taken as text: the toggles and the box own the flags | One source per field; no surprise rewrites | Re-parsing the whole line in the inspector |
| The width of a prototype classifier | 160 for all four, then sized to the content | Room for the default names; consistent palette | Per-kind widths |
| How the abstract toggle shows for attributes | Hidden; it shows for operations only | Abstract attributes are not UML | Shown but disabled |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 724 passed, 0 failed (22 new). No fix cycle.
- Doc sweep: no document lists the palette, the menus or the inspector, so none was edited.
