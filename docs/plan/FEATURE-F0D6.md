# FEATURE-F0D6 — Edit several shapes in the inspector

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-f0d6-multi-shape-inspector`
**Run:** feature/2026-12-21-creation-modes-fonts-selection

## Objective

When several shapes are selected, the inspector shows the geometry fields — X, Y, Width, Height,
Rotation and Corner radius — with the shared value when every selected shape has the same one and an
empty field ("Mixed") otherwise. A value typed in a field applies to every selected shape, as one
undo step.

## Context & constraints

- `InspectorViewModel` shows the *Geometry* section only for a single shape (`IsSingleShape`); its
  fields are `double?` properties written through `SetGeometry` → `DiagramEditor.UpdateShape(id, …)`,
  read back by `Refresh()` after every change (a refused value snaps back).
- `DiagramEditor.SetCornerRadius` already applies to every selected, unpinned rectangle.
- `UpdateShape` refuses pinned shapes, non-finite values and sides below `Shape.MinSize`, rounds the
  result and normalizes the rotation.
- The fields are `Enigma.Avalonia.Desktop` `DoubleEditor`s bound `UpdateSourceTrigger=LostFocus`;
  without `NullWhenEmpty="True"` an empty field commits `0`.
- `HasShapes` is true when the selection holds shapes only (a mixed selection shows the colours only).

## Decisions

| Decision | Rationale |
|---|---|
| Multi-capable fields: X, Y, Width, Height, Rotation, Corner radius | The draft's "corner radius, rotation, etc."; the fields of the Geometry section |
| Text, icon and UML sections stay single-shape | Identical text on several shapes is rarely wanted; the icon and UML editors act on one element |
| A field shows the common value, else empty with the placeholder "Mixed" | "Maybe no value in them because the shapes can have different values" |
| An empty field commits nothing (`NullWhenEmpty="True"`) | Tabbing through a mixed field must not set every shape to 0 |
| One undo step per field commit, pinned shapes skipped | As the single-shape editor does; pinned shapes never move |
| The section shows when the selection is shapes only (`HasShapes`) | Same rule as the Pinned box; a mixed selection keeps the colours only |
| Width/Height keep the proportions of a uniform shape (icon) per shape | As the single-shape editor does |

## Steps

1. `DiagramEditor.UpdateShapes(IEnumerable<string> ids, Func<Shape, Shape> update)`: one undo step;
   each listed, unpinned shape goes through the same checks, rounding and rotation normalization as
   `UpdateShape` (a refused shape is left as it is, the others change); `UpdateShape` delegates to it.
2. `InspectorViewModel`:
   - `IsGeometryVisible` (= `HasShapes`); `IsGeometryEditable` = some selected shape is unpinned;
   - `X`, `Y`, `Width`, `Height`, `Rotation` read the common value of the selected shapes (`null`
     when they differ) and write through `UpdateShapes` over the selected shapes;
   - `ShowCornerRadius` = some selected shape is a rectangle; `CornerRadius` = the common radius of
     the selected rectangles (null when they differ), written through `SetCornerRadius`;
   - `IsSingleShape` keeps its meaning for the sections that stay single-shape.
3. `InspectorView.axaml`: *Geometry* visible on `IsGeometryVisible`; the six editors get
   `NullWhenEmpty="True"` and `PlaceholderText="Mixed"`.
4. Tests — Core `DiagramEditorUpdateShapesTests`: several shapes change as one undo step; pinned
   skipped; an invalid result for one shape leaves it while the others change; unknown ids ignored.
   Desktop `InspectorViewModelMultiTests`: common value shown, differing → null; setting Rotation /
   X / Width applies to all (one undo); a `null` write changes nothing; corner radius only for
   rectangles; pinned-only selection is not editable; a single shape behaves as before. Headless
   `InspectorViewTests`: the Geometry section is visible for two shapes and an empty field shows "Mixed".

## Acceptance criteria

- With 2+ shapes selected the Geometry fields are visible; equal values are shown, different ones
  are empty with "Mixed".
- Typing a value and leaving the field sets it on every selected unpinned shape, as one undo step.
- Leaving an empty field changes nothing.
- A single selected shape behaves as before.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Relative edits (`+10`), editing text/icon/UML of several shapes, geometry for mixed shape +
  connector selections, the font fields (`FEATURE-30F3`, which builds on this).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which fields become multi-capable | X, Y, Width, Height, Rotation, Corner radius | The Geometry section, named by the draft | Also Text (destructive), icon and UML (single-element editors) |
| How different values show | Empty field, placeholder "Mixed" | The draft's "no value"; the placeholder says why | The first shape's value (misleading) |
| Pinned shapes in a multi edit | Skipped | Pinned means locked in place | Refusing the whole edit |
| Undo granularity | One step per committed field | As every other inspector edit | One step per shape |
