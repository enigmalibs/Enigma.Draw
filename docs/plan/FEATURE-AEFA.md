# FEATURE-AEFA — UML fonts, add buttons & separators

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-aefa-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-21-uml-panels-connector-ends

## Objective

UML classifiers (class, abstract class, interface, enumeration) get a **font size and family** like
geometric shapes; the two "+" handles beside a classifier each add a row **to their own compartment**;
and the lines **between compartments are thinner** than the outline.

## Context & constraints

- `UmlClassifierLayout.Compute` lays a classifier out with fixed constants: name 13, keyword 11,
  members 12, line height 20, keyword line 16, paddings 6 / 4, empty compartment 12, inset 8, min
  width 100. `DiagramEditor.Apply` re-sizes every classifier to its content (`UmlNormalizer`).
- `TextEditing.FontSizeOf` / `FontOf` give the inline editor its font; `TextEditing.UmlBounds` places
  a new row with `CompartmentPaddingY` and `LineHeight`.
- FEATURE-30F3 gave geometric shapes `FontSize` / `FontFamily`, `DiagramEditor.SetFontSize` /
  `SetFontFamily` and the inspector's *Text* section (`ShowFont`, `FontSize`, `FontFamily`).
- Today a member typed in either compartment goes to *operations* when its signature contains `(`,
  else to *attributes* — on the canvas (`TextEditing.CommitMember`) and in the inspector
  (`UmlInspectorViewModel.UpdateMember`), which also moves an edited row. The "+" handle, the context
  menu's *Add Attribute* / *Add Operation* and the inspector's buttons all name a compartment.
- `DiagramRenderer.RenderClassifier` strokes the separators with the outline's 1.5 stroke.
- File format v1: optional properties are ignored by older readers (no version bump).

## Decisions

| Decision | Rationale |
|---|---|
| One `fontSize` + `fontFamily` per classifier; the size is the member rows' size (default 12) | Members are most of the text; one field like geometric shapes |
| Everything else scales with `fontSize / 12`: name 13/12, keyword 11/12, line heights, paddings, inset, min width | A bigger font gives the same-looking box, bigger; 12 reproduces today's layout exactly |
| Bounds 4–400 (the geometric shapes' `MinFontSize` / `MaxFontSize`), family `null` = default font | One rule for every font field |
| Two "+" kept; **the compartment decides** | The "+" sits beside its compartment, and every other entry point (menu, inspector) names one |
| An operation typed without a parameter list gets `()` after its name (`Save` → `Save()`, `count: int` → `count(): int`) | It reads as an operation in UML notation |
| Rows never move between compartments when edited, on the canvas or in the inspector | Predictable; the compartment is the user's choice |
| Separators: half the outline's thickness | Clearly thinner, still visible when exported |

## PHASE01 — Classifier font model & layout

**Status:** DONE
**Branch:** `feature/feature-aefa-phase01-classifier-font-model`

### Steps

1. `UmlClassifierShape`: `DefaultFontSize = 12`, `double FontSize` (default 12), `string? FontFamily`.
2. `UmlClassifierLayout`: the constants stay the 100 % values; `Compute` scales them by
   `FontSize / DefaultFontSize` (a `UmlMetrics`-style helper, public, so `TextEditing` and the
   interaction code use the same numbers); every row's `TextStyle` carries the family. Public helpers
   for the scaled name / keyword / member styles.
3. `TextEditing.FontOf`: for a UML part, the classifier's scaled size and family (name bold);
   `UmlBounds` uses the scaled line height and padding.
4. `DiagramValidator.NormalizeClassifier`: non-finite size → 12; clamp to [4, 400]; blank family →
   `null`, others trimmed.
5. `docs/file-format.md`: `fontSize` and `fontFamily` rows in the *UmlClassifierShape* table.
6. Tests — Core: layout at 12 unchanged (existing tests), at 24 every height doubled and the styles
   carry the size and family; validator clamping/trimming; serializer round trip with and without
   the properties; `TextEditing.FontOf` / `GetWorldBounds` for UML parts at 24; renderer passes the
   family to `DrawText` (recording surface).

### Acceptance criteria

- A classifier with `"fontSize": 24, "fontFamily": "DejaVu Serif"` draws all its text in that font,
  at 24 for members (26 for the name, 22 for the keyword), and its box grows to fit; a file without
  them looks exactly as before.
- Out-of-range sizes are clamped on load; the inline editor edits a row at its scaled size and font.
- Build with 0 new warnings; all tests pass.

## PHASE02 — Classifier font fields in inspector

**Status:** TODO
**Branch:** `feature/feature-aefa-phase02-classifier-font-fields`

### Steps

1. `DiagramEditor.SetFontSize` / `SetFontFamily`: also restyle selected `UmlClassifierShape`s (same
   clamping, pinned included, one undo step); the classifier re-sizes to its content through `Apply`.
2. `InspectorViewModel`: `ShowFont` when the selection is shapes only and each is geometric or a
   classifier; `FontSize` / `FontFamily` read the common value over both kinds.
3. `InspectorView`: the *Text* section shows for classifiers (the text box stays single geometric
   shape only); the section comment updated.
4. Tests — Core `DiagramEditorFontTests` (a classifier grows with its font, one undo step, mixed
   selection); Desktop `InspectorViewModelFontTests` (classifier shows the fields, mixed geometric +
   classifier shows "Mixed" sizes 13/12, an icon in the selection hides them), headless
   `InspectorViewTests` (fields visible for a classifier).

### Acceptance criteria

- Selecting one or several classifiers (with or without geometric shapes) shows *Font size* and
  *Font family*; a change restyles them all at once, as one undo step, and each classifier resizes.
- Build with 0 new warnings; all tests pass.

## PHASE03 — Each + adds to its own compartment

**Status:** TODO
**Branch:** `feature/feature-aefa-phase03-plus-adds-own-compartment`

### Steps

1. `UmlMemberText.AsOperation(UmlMember)`: unchanged when the signature contains `(`; else `()`
   inserted after the name — before the first `:` (name trimmed), else appended; an empty signature
   stays empty.
2. `TextEditing.CommitMember`: the destination is the edited part's compartment; operations go
   through `AsOperation`; an existing row is replaced in place, never moved. `Enter` → a new row in the
   same compartment, `Tab` → the other one (unchanged).
3. `UmlInspectorViewModel.UpdateMember`: the same rule (replace in place, operations through
   `AsOperation`); the comment updated.
4. Tests — Core `UmlMemberTextTests` (`AsOperation` cases), `UmlTextEditingTests` (a "+" of the
   operations compartment with `Save` → operation `Save()`; `foo()` typed as an attribute stays an
   attribute; editing never moves a row; rewrite the tests that asserted the old sorting); Desktop
   `UmlInspectorViewModelTests` (editing a signature keeps its compartment).

### Acceptance criteria

- The upper "+" always adds an attribute, the lower one an operation, whatever is typed; `Save` typed
  as an operation shows `Save()`.
- Build with 0 new warnings; all tests pass.

## PHASE04 — Thinner compartment separators

**Status:** TODO
**Branch:** `feature/feature-aefa-phase04-thinner-separators`

### Steps

1. `DiagramRenderer`: `UmlSeparatorThickness = ShapeStrokeThickness / 2`; `RenderClassifier` strokes
   the compartment lines with it (the outline keeps 1.5). Applies to the canvas, PNG and SVG alike.
2. Tests — Core `UmlRenderingTests`: the outline path is stroked at 1.5, every separator at 0.75;
   SVG output carries `stroke-width="0.75"` for them.

### Acceptance criteria

- The lines between a classifier's compartments are visibly thinner than its outline, on screen and
  in exports.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Separate sizes for the name and the members; bold/italic controls; text colour.
- A single "+" with automatic sorting (rejected below); moving a row to the other compartment by drag.
- Fonts for connector labels.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Two "+" or one | Two; the compartment decides | Matches where each "+" sits and every other entry point (context menu, inspector buttons); the user's first reading | One "+" with sorting by `(` (hides where a row goes; would also need menus and inspector changed to one "Add member") |
| Operation without `()` | `()` inserted after the name | UML notation; the row looks like what it is | Keeping it verbatim (looks like an attribute); refusing it |
| Attribute typed with `(` | Kept as an attribute, verbatim | The user chose the compartment | Silently moving it (the confusing behaviour reported) |
| What "font size" of a classifier means | The member size (default 12); the rest scales with it | One field; old files unchanged at 12 | Name size; separate name/member sizes |
| Scale the paddings and min width too | Yes | Proportional look at any size | Only the text (cramped rows at large sizes) |
| Font bounds | 4–400, as geometric shapes | One rule | Separate UML bounds |
| Separator thickness | Half the outline (0.75) | Clearly thinner, still prints | A hairline (vanishes in PNG at 1×) |
| Font fields with a mixed selection | Shown when every shape is geometric or a classifier | Both kinds have text fonts | Classifier-only selections |
