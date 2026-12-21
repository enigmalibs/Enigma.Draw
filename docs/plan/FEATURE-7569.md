# FEATURE-7569 — UML class diagrams

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-7569-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Draw UML class diagrams in the standard notation and edit them quickly:

1. the classifier shape — class, abstract class, interface, enumeration — with its model, layout,
   rendering and file format;
2. editing on the canvas: double-click a name or a member, type `+ name: Type`, `Enter` adds the
   next row;
3. the UML palette category and a structured editor in the inspector.

The UML relationships (association, inheritance, implementation, dependency, aggregation,
composition) are connector kinds delivered by `FEATURE-F434`.

## Context & constraints

- Builds on every earlier item; the names used here (`Shape`, `DiagramEditor`, `DiagramSession`,
  `DiagramRenderer`, `ITextMeasurer`, `ShapeCapabilities`, `TextEditing`, `TextEditTarget`,
  `InteractionController`, `ShapeCatalog`, `InspectorViewModel`) are theirs.
- **Notation rules applied** (UML 2 class diagram):
  - a classifier is a rectangle split into compartments by horizontal lines: name, then attributes,
    then operations; an enumeration has name, then literals;
  - the name is bold and centred; an **abstract** class's name is bold italic;
  - an interface carries the keyword `«interface»` above its name, an enumeration `«enumeration»`;
  - a member reads `visibility signature`, with visibility `+` public, `-` private, `#` protected,
    `~` package; an attribute's signature is `name: Type` (optionally `= default`), an operation's
    `name(parameter: Type, …): ReturnType`;
  - a **static** member is underlined; an **abstract** operation is italic.
- A classifier's height is **always** the height of its content, and its width never goes below
  its content's width; the user only chooses a larger width. Other UML diagram types will come
  later: the model is a new `Shape` subtype, so they add subtypes without touching this one.

### Layout constants (`UmlClassifierLayout`), world units

| Constant | Value | Use |
|---|---|---|
| `MinWidth` | 100 | Narrowest classifier |
| `PaddingX` | 8 | Left/right text inset |
| `LineHeight` | 20 | One name or member row |
| `StereotypeLineHeight` | 16 | The `«…»` row |
| `NamePaddingY` | 6 | Above and below the name block |
| `CompartmentPaddingY` | 4 | Above and below a compartment's rows |
| `EmptyCompartmentHeight` | 12 | A compartment without rows |
| `NameFontSize` / `StereotypeFontSize` / `MemberFontSize` | 13 / 11 / 12 | |

Name block height = `2 × NamePaddingY + (stereotype ? StereotypeLineHeight : 0) + LineHeight`.
Compartment height = `EmptyCompartmentHeight`, or `2 × CompartmentPaddingY + rows × LineHeight`.
Content width = `max(MinWidth, ceil(2 × PaddingX + widest row text))`.

## Decisions

| Decision | Rationale |
|---|---|
| One `UmlClassifierShape` with `Kind` (Class, Interface, Enumeration) and `IsAbstract` | The three share everything but the keyword and the compartments |
| A member is `Visibility` + free-text `Signature` + `IsStatic` + `IsAbstract` | Fast to type and to parse; the flags are what the notation needs to render correctly |
| Typed syntax: `+ - # ~` prefix; `{static}` / `{abstract}` markers (or the leading words `static` / `abstract`) | The PlantUML spelling many users already know |
| A member whose signature contains `(` is an operation, whatever compartment it was typed in | One "add a member" flow; the box sorts itself |
| Class and interface always draw both member compartments, even empty | The recognisable three-compartment box |
| Rapid entry: `Enter` commits and opens the next row, `Tab` commits and jumps to the other compartment, an empty new row ends it, emptying an existing row deletes it | A whole class is typed without the mouse |
| "+" handles beside each compartment of the selected classifier | A visible affordance for adding members |
| Classifiers resize horizontally only | Height follows content |
| The inline editor is not rotated: on a rotated classifier it sits at the shape's centre | Rotated class boxes are rare; rotating a text box is not worth the complexity |

## PHASE01 — Classifier model, layout & rendering

**Status:** DONE
**Branch:** `feature/feature-7569-phase01-classifier-model-rendering`

### Steps

1. Core `Uml/`: `enum UmlClassifierKind { Class, Interface, Enumeration }`, `enum UmlVisibility {
   None, Public, Private, Protected, Package }`, `sealed record UmlMember` (`UmlVisibility
   Visibility`, `string Signature = ""`, `bool IsStatic`, `bool IsAbstract`).
2. Core `Model/UmlClassifierShape : Shape`: `UmlClassifierKind Kind`, `bool IsAbstract`,
   `string Name = "Class"`, `ImmutableList<UmlMember> Attributes`, `Operations`,
   `ImmutableList<string> Literals` (all default empty);
   `[JsonDerivedType(typeof(UmlClassifierShape), "umlClassifier")]` on `Shape`.
   `DiagramValidator`: null `Name` → `""`; null lists → empty; null members or literals dropped;
   null `Signature` → `""`; `IsAbstract` forced false unless `Kind == Class`.
3. Core `Uml/UmlMemberText`:
   - `UmlMember Parse(string line)`: trim; a leading `+`, `-`, `#` or `~` sets the visibility and is
     removed; every `{static}` / `{abstract}` (case-insensitive) sets its flag and is removed; then
     leading words `static` / `abstract` (case-insensitive, any order) do the same; runs of white
     space collapse to one space; the rest, trimmed, is the signature;
   - `string Format(UmlMember)`: the symbol and a space (nothing for `None`), `{static} ` then
     `{abstract} ` when set, the signature — `Parse(Format(m)) == m`;
   - `string Display(UmlMember)`: the symbol and a space, then the signature (flags are drawn, not
     written); `bool IsOperation(string signature)`: contains `(`.
4. Core `Uml/UmlClassifierLayout` with the constants above:
   - `enum UmlPart { Stereotype, Name, Attribute, Operation, Literal }`;
     `UmlRow(UmlPart Part, int Index, Rect2D Bounds, string Text, TextStyle Style, bool Centered)`;
     `UmlCompartment(UmlPart Part, Rect2D Bounds)`; `UmlLayout(Size2D MinSize, ImmutableArray<UmlRow>
     Rows, ImmutableArray<UmlCompartment> Compartments)` — local coordinates, rows as wide as the
     shape;
   - `UmlLayout Compute(UmlClassifierShape, ITextMeasurer)`: the stereotype row (`«interface»` /
     `«enumeration»`, none for a class), the name row (bold; italic too when `IsAbstract`), then for
     Class/Interface the attribute rows and the operation rows (`Display` text; underline when
     static; italic when abstract), for Enumeration the literal rows;
   - `UmlClassifierShape Normalize(UmlClassifierShape, ITextMeasurer)`: `Width = max(Width,
     MinSize.Width)`, `Height = MinSize.Height`, rounded; the same instance when unchanged;
   - `(UmlPart Part, int Index)? HitTest(UmlLayout, Point2D local)`: the row under the point; else
     the compartment under it with `Index = −1`; else null.
5. Normalization is automatic: `DiagramEditor` takes an optional constructor parameter
   `ITextMeasurer? measurer` (default `ApproximateTextMeasurer`; `DiagramSessionFactory` passes the
   real one) and passes every document it adopts — in the constructor, `Apply` and `Preview` —
   through `UmlNormalizer.Normalize(DiagramDocument, ITextMeasurer)`, which normalizes each
   classifier and returns the same document when none changed. The constructor's result is the
   saved baseline, so opening a file never marks it dirty.
6. `ShapeCapabilities.GetResizeMode` returns `HorizontalOnly` for a classifier.
   `ResizeMath.Resize` gains an optional `Size2D? minimumSize`; the controller passes the layout's
   `MinSize` so the fixed edge stays fixed at the minimum width.
7. `DiagramRenderer`, classifier case, under `LocalToWorld`: the outline rectangle (palette fill and
   stroke, 1.5); a stroke-only line across the top of every compartment but the first; each row's
   text in the theme's `Text` colour — centred rows centred on the shape's width, member rows from
   `PaddingX`, vertically centred in the row.
8. `docs/file-format.md`: the `"umlClassifier"` type and `UmlMember`.
   `docs/samples/uml-class.edraw`: an abstract class with attributes and an abstract operation, a
   class with a static member, an interface, an enumeration, joined by Inheritance, Implementation,
   Composition and Dependency connectors with multiplicity labels.
9. Tests — Core `UmlMemberTextTests` (a theory: `+ name: string`; `- count: int = 0`;
   `# Save(path: string): bool`; `~x`; no symbol; `{static}` before and after; `static` word;
   `{abstract}`; both flags; extra spaces; empty line; `Format` round trip; `IsOperation`),
   `UmlClassifierLayoutTests` (heights for 0/1/3 rows per compartment; the stereotype adds 16;
   an enumeration has two compartments; the minimum width follows the widest row; row styles;
   `HitTest` on a row, an empty compartment, outside), `UmlNormalizeTests`,
   `UmlSerializationTests` (round trip; discriminator; validator rules),
   `UmlRenderingTests` (separator count 2 for a class, 1 for an enumeration; the abstract name is
   italic; a static member is underlined; `«interface»` is drawn), editor test (opening a document
   whose classifier is too small normalizes it without making the editor dirty).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Opening `docs/samples/uml-class.edraw` shows the four classifiers in standard notation —
  keywords, italic abstract names and operations, underlined static members, visibility symbols —
  each as tall as its content, with the UML connectors between them.
- A classifier can be moved, recoloured, rotated and resized in width only, never narrower than its
  text.

## PHASE02 — Inline UML editing on the canvas

**Status:** TODO
**Branch:** `feature/feature-7569-phase02-inline-uml-editing`

### Steps

1. `DiagramEditor.UpdateClassifier(string id, Func<UmlClassifierShape, UmlClassifierShape> update)`
   — one history entry, none when unchanged (pinning does not block content edits).
2. `TextEditPart` gains `UmlName`, `UmlAttribute`, `UmlOperation`, `UmlLiteral`. `TextEditing`:
   - `GetText`: the name; `UmlMemberText.Format` of the member; the literal; `""` for `IsNew`;
   - `GetWorldBounds`: the row's bounds in world coordinates; for `IsNew`, a `LineHeight`-tall strip
     at the bottom of that compartment; for a rotated classifier, a rectangle of the row's size
     centred on the shape's centre;
   - `Commit` (each through `UpdateClassifier`), returning the next target:
     - **name**: a non-empty trimmed text replaces the name. `Enter` or `Tab` → a new row in the
       first member part (`UmlAttribute`, or `UmlLiteral` for an enumeration); `FocusLost` → null;
     - **existing member**: empty text removes it (next: null). Otherwise parse it; its destination
       is `Operations` when `IsOperation`, else `Attributes`; replaced in place, or moved to the end
       of the other list. `Enter` → a new row in the destination part; `Tab` → a new row in the
       other part; `FocusLost` → null;
     - **new member**: empty text changes nothing (next: null — this ends rapid entry). Otherwise
       parse and append to its destination; next as above;
     - **literal**: trimmed; empty removes (existing) or ends (new); `Enter` and `Tab` → a new
       literal row.
3. `InteractionController`:
   - a left double-click on a classifier: `HitTest` the local point — a row edits that row; a
     compartment (`Index = −1`) starts a new row there; the name block edits the name;
   - `RequestTextEdit()` on a single selected classifier edits its name;
   - `HandleKind` gains `AddAttribute`, `AddOperation`, `AddLiteral`; for a single selected
     classifier, `Handles` also holds one per member compartment, 14 screen pixels right of the
     shape's right edge at the compartment's vertical centre (rotated with the shape); pressing one
     raises `TextEditRequested` for a new row in that part.
4. `DiagramView` inline editor: for the UML parts it is single-line and left-aligned (centred for
   the name), font size from the row's style × zoom, with a placeholder — `+ name: Type`,
   `+ Operation(arg: Type): Type`, `LITERAL`. `Enter` → `Commit(..., Enter)`, `Tab` →
   `Commit(..., Tab)` (the key is handled so focus does not move), `Escape` cancels, lost focus →
   `Commit(..., FocusLost)`; a returned target is edited at once.
5. `DiagramCanvas` draws the three add handles as 16-pixel circles outlined in `Accent` with a
   plus sign.
6. Tests — Core `UmlTextEditingTests`: the whole chain on a new class — name `Order` + `Enter` →
   new attribute; `- id: int` + `Enter` → appended, next is a new attribute; `+ Total(): decimal` +
   `Enter` → appended to operations, next is a new operation; empty + `Enter` → null. Also: editing
   an attribute into an operation moves it; emptying a member removes it; `Tab` switches
   compartment; enumeration literals; `FocusLost` never chains; every commit is one undo step and
   the shape's height grows by `LineHeight` per added row. Controller tests: double-click targets
   (row, empty compartment, name); the add handles exist only for a single selected classifier and
   request the right part. Headless `UmlInlineEditorTests`: double-click a member, type, `Enter` →
   the member changed and the editor reopened on a new row.

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- Starting from an empty class: double-click the name, type it, `Enter`, type `- id: int`, `Enter`,
  type `+ Save(): void`, `Enter`, `Enter` — the class now has one attribute and one operation in
  the right compartments, and the box grew as the rows were added.
- Clearing a member's text deletes it; `Esc` leaves it untouched; the "+" handles and a
  double-click on an empty compartment add members.

## PHASE03 — UML palette & inspector editor

**Status:** TODO
**Branch:** `feature/feature-7569-phase03-uml-palette-inspector`

### Steps

1. `ShapeCatalog`, category `Uml`: `uml-class` "Class" (`Name = "ClassName"`, width 160),
   `uml-abstract-class` "Abstract class" (`IsAbstract`, `Name = "AbstractClass"`), `uml-interface`
   "Interface" (`Kind = Interface`, `Name = "InterfaceName"`), `uml-enumeration` "Enumeration"
   (`Kind = Enumeration`, `Name = "EnumName"`), `uml-note` "Note" (`GeometricShape` `Note` 140×80).
   `PaletteViewModel.Categories` gains the *UML* category; adding a classifier from the palette or
   the context menu calls `Interaction.RequestTextEdit()` right after, so its name is being edited.
2. `ViewModels/UmlInspectorViewModel` (exposed as `InspectorViewModel.Uml`, shown for a single
   selected classifier; every change goes through `UpdateClassifier`):
   - `UmlClassifierKind Kind` (changing it clears `IsAbstract` unless the new kind is `Class`; the
     member lists are kept, merely not shown for an enumeration), `bool IsAbstract`, `bool
     CanBeAbstract`, `string Name`;
   - `ObservableCollection<UmlMemberRowViewModel> Attributes` and `Operations` — a row has
     `UmlVisibility Visibility`, `string Signature`, `bool IsStatic`, `bool IsAbstract` (operations
     only), `MoveUpCommand`, `MoveDownCommand`, `RemoveCommand`; a signature edited to gain or lose
     its `(` moves the member to the other list, as on the canvas;
   - `AddAttributeCommand` (appends `- name: Type`), `AddOperationCommand` (appends
     `+ Operation(): void`);
   - `ObservableCollection<UmlLiteralRowViewModel> Literals` (`Text`, move up/down, remove) and
     `AddLiteralCommand` (appends `LITERAL`) for an enumeration;
   - on a document change the rows are updated in place when the counts are unchanged, rebuilt
     otherwise, so a field being typed in keeps the focus.
3. `InspectorView`: section *UML* — Kind `ComboBox`, *Abstract* check box, Name `TextEditor`; then
   *Attributes* and *Operations* (or *Literals*): per row a 52-pixel visibility `ComboBox` showing
   `+ − # ~` and a blank, the signature text box, toggle buttons "S" (static, underlined) and "A"
   (abstract, italic) with tooltips and automation names, and three icon buttons (`CaretUp`,
   `CaretDown`, `Trash`); an *Add attribute* / *Add operation* / *Add literal* button under each
   list. Text fields apply on focus loss.
4. `ViewModels/UmlCommandsViewModel` (needs `ActiveSession`; exposed as
   `MainWindowViewModel.Uml`): `AddAttributeCommand`, `AddOperationCommand`, `AddLiteralCommand` —
   each raises the inline editor on a new row of the single selected classifier — with
   `IsClassifierSelected` and `IsEnumerationSelected`. The shape context menu gains, for a
   classifier, *Add Attribute* and *Add Operation*, or *Add Literal*, above *Edit Text*.
5. Tests — Core `ShapeCatalogUmlTests` (five entries; every `ShapeKind` is now offered; created
   classifiers are normalized). Desktop `UmlInspectorViewModelTests` (add, remove, move up and down,
   edit signature, toggle static and abstract, change visibility — each updates the document in one
   undo step; the `(` rule moves a member; kind change rules; rows survive an unrelated change
   without being rebuilt), `UmlCommandsViewModelTests`, `PaletteViewModelUmlTests` (adding a class
   requests the name edit).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- The palette's *UML* category adds a class, an abstract class, an interface, an enumeration and a
  note; a new classifier appears with its name ready to type.
- The inspector lists a classifier's members; adding, removing, reordering, retyping them and
  toggling visibility, static and abstract update the canvas at once, in standard notation.
- A complete class diagram — classifiers, members, inheritance / implementation / aggregation /
  composition connectors — can be built, saved, closed and reopened unchanged.

## Out of scope

- Other UML diagrams (sequence, use case, activity, state, component, package), generics/template
  boxes, nested classifiers, operation compartments on enumerations, stereotypes other than the two
  keywords, parsed parameters or types (a signature is text), code generation or import.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How members are stored | Visibility + signature text + two flags | The notation is fully renderable; typing stays free-form | Fully parsed name/type/parameter lists — slower to edit and brittle |
| What "easily editable" means | Inline rapid entry on the canvas, plus a structured inspector | Keyboard-only authoring for speed, a form for precision | A modal "edit class" dialog |
| Marker syntax for static/abstract | `{static}` / `{abstract}`, or the leading words | PlantUML users know it; the words are what a C# developer types | Buttons only |
| Empty compartments | Drawn | The standard three-compartment silhouette | Hiding them (allowed by UML, but the box then changes shape as members come and go) |
| Sizing | Height from content, width ≥ content | A class box that cuts its text is a broken diagram | Free resize with clipping or scrolling |
| Font metrics differ between machines | Normalization re-measures on open, without marking the file dirty | The box always fits its text where it is shown | Storing measured sizes as authoritative |
| Where the note lives | A standard `Note` shape listed in the UML category | Class diagrams use notes; no new type needed | A UML-specific note type |
