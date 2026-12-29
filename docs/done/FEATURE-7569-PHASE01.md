# FEATURE-7569-PHASE01 — Classifier model, layout & rendering

## Summary

UML classifiers (class, interface, enumeration) are a new shape type, `UmlClassifierShape`, stored
as `"umlClassifier"`. They are drawn in standard notation:
- `«interface»` / `«enumeration»` keywords;
- a bold name, italic when the class is abstract;
- separators between the compartments;
- each member shown as its visibility symbol and signature, underlined when static, italic when abstract.

`UmlMemberText` parses typed lines (`+ {static} count: int`) and formats them back.
`UmlClassifierLayout` lays a classifier out with the plan's constants and hit-tests its rows.

Every document the editor takes on goes through `UmlNormalizer`: when it opens, after each edit and
during each preview. So a classifier is always exactly as tall as its content and never narrower
than its text. A classifier resizes horizontally only, and the resize stops at its content width.
Opening a file never marks it dirty.

`docs/samples/uml-class.edraw` shows the four kinds joined by the four UML relationships.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Uml/{UmlMember,UmlMemberText,UmlClassifierLayout,UmlNormalizer}.cs`
- `src/Enigma.Draw.Core/Model/UmlClassifierShape.cs`
- `docs/samples/uml-class.edraw`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Uml/{UmlMemberTextTests,UmlClassifierLayoutTests,UmlNormalizeTests,UmlSerializationTests,UmlRenderingTests}.cs`

Modified:
- `src/Enigma.Draw.Core/Model/Shape.cs`
- `src/Enigma.Draw.Core/Editing/{DiagramEditor,ShapeCapabilities,ResizeMath}.cs`
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs`
- `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`
- `src/Enigma.Draw.Desktop/Services/DiagramSessionFactory.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/{Enigma.Draw.Desktop.UnitTests.csproj,Controls/DiagramCanvasTests.cs}`
- `docs/file-format.md`, `docs/roadmap.md`, `docs/plan/FEATURE-7569.md`

## Deviations & follow-ups

- **Member enums.** `UmlClassifierKind` and `UmlVisibility` are declared in `Uml/UmlMember.cs` beside
  the member record.
- **Member equality.** `UmlMember` uses init properties, like `Connector`, rather than a positional
  record; its value equality is unchanged.
- **Normalizer cache.** `UmlNormalizer` remembers, per measurer, the classifier instances it has
  already sized, in a weak table. Each edit then re-measures only the classifiers that changed.
- **Validator.** It also maps an undefined `kind` to `class` and an undefined `visibility` to `none`.
- **Keyword hit test.** The keyword row is its own `UmlPart.Stereotype` (index 0) in `HitTest`.
  Editing it is PHASE02's concern.
- **Inspector.** Until PHASE03 adds the UML editor, the inspector's heading for a classifier reads
  "Shape".
- **Sample sizes.** The sample's sizes come from `ApproximateTextMeasurer`. The app re-sizes the
  classifiers on opening without marking the file dirty.
- **Manual check.** Not performed in this unattended run. A headless test opens the sample with the
  Avalonia measurer and checks that each height matches its content and that the enumeration's fill
  is drawn.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where a rotated classifier grows when its content grows | From its stored top-left `x`/`y` | Same rule as every other size change in the model | Keeping its centre fixed |
| Empty rows | Laid out (so they can be hit and edited) but no text drawn | An empty new row must be clickable in PHASE02 | Skipping them in the layout |
| The resize minimum during a drag | The controller measures with the session's measurer | The same measurer the canvas draws with | The editor's measurer (not exposed) |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 683 passed, 0 failed (42 new). No fix cycle.
- Doc sweep: `docs/file-format.md` gains the `umlClassifier` type, `UmlMember`, the classifier kinds
  and visibilities, and the validator rules.
