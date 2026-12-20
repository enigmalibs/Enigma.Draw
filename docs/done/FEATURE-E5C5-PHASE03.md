# FEATURE-E5C5-PHASE03 — Align, distribute, pin & z-order

## Summary

Selections can be lined up (left, centre, right, top, middle, bottom), spaced evenly (horizontally,
vertically), stacked (Bring to Front `Ctrl+Shift+F`, Send to Back `Ctrl+Shift+B`) and pinned
(`Ctrl+L`), from the *Arrange* menu and — for several shapes — from eight icon buttons in the
inspector. Each is one undo step. Arranging works on bounding boxes, so a rotated shape aligns by the
box around it. A pinned shape is a position lock: it cannot be dragged, nudged, resized, rotated or
edited in the inspector (its geometry fields are disabled), and the rest of a selection aligns and
distributes against it. Selected, it draws a dashed outline and a 12-pixel pin badge in the accent.

## Files/modules touched

Created: `src/Enigma.Draw.Core/Editing/ArrangeOperations.cs`; tests
`tests/Enigma.Draw.Core.UnitTests/Editing/{AlignTests,DistributeTests,ZOrderTests,PinTests}.cs`.

Modified: `Core/Editing/DiagramEditor.cs` (`Align`, `Distribute`, `BringToFront`, `SendToBack`,
`TogglePinned`; `UpdateShape` and `SetCornerRadius` skip pinned shapes),
`Desktop/ViewModels/{ArrangeCommandsViewModel,InspectorViewModel}.cs`, `Desktop/Views/{InspectorView,MainWindow}.axaml`,
`Desktop/Controls/DiagramCanvas.cs`, tests `…/ViewModels/{ArrangeCommandsViewModelTests,InspectorViewModelTests}.cs`,
`…/Views/InspectorViewTests.cs`, `…/Controls/DiagramCanvasTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-E5C5.md`.

## Deviations & follow-ups

- `InspectorViewModel` now takes `ArrangeCommandsViewModel` and exposes it as `Arrange`, so the
  inspector's buttons bind to the same commands as the menu.
- The rotation commands now need a selected shape through the same helper; behaviour unchanged.
- The pin badge is drawn only while the pinned shape is selected (with the outline), never exported.
- The menu's pin entry is one item whose header follows `PinHeader` ("Pin" / "Unpin").
- Manual checks were not performed in this unattended run; the badge is covered by a headless pixel
  test, the rest by Core and view-model tests.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the pin badge sits | Just outside the box's top-right corner | Never covers the shape or its text | Inside the corner |
| Which shapes the inspector's Arrange section needs | Two or more selected (`IsMultipleShapes`); each button keeps its own threshold | One threshold for showing the section, the commands disable themselves | Hiding Distribute below three |
| Ctrl+Shift+F / Ctrl+Shift+B / Ctrl+L while a text field has focus | Left as window key bindings | Same as the other shortcuts; text boxes do not use these gestures | Scoping them to the canvas |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 437 passed, 0 failed (35 new). One fix cycle: the
  undo-step test picked data where Distribute vertically and Send to Back rightly changed nothing.
- Doc sweep: no document describes arranging; none edited.
