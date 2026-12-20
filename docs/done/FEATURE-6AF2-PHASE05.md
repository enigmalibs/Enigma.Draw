# FEATURE-6AF2-PHASE05 — Resize & rotate handles

## Summary

A single selected, unpinned shape now shows eight resize handles and a rotate handle. Resizing
(`ResizeMath`) keeps the opposite edge or corner fixed in the world, also on a rotated shape,
never below `Shape.MinSize` and never flipping; `Shift` keeps the aspect ratio on a corner.
Rotating (`RotateMath`) follows the pointer in whole degrees, in 15° steps with `Shift` and 5° with
`Ctrl`; a double-click on the rotate handle resets to 0°. Each gesture is one undo step and `Esc`
aborts it. An *Arrange* menu rotates the selection by ±90° (`Ctrl+R`) and resets it
(`Ctrl+Shift+R`); the status bar reads `120 × 60 at 30°` for one shape.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Editing/{ShapeCapabilities,ResizeMath,RotateMath}.cs`, `src/Enigma.Draw.Core/Interaction/SelectionHandles.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ArrangeCommandsViewModel.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Editing/{ResizeMathTests,RotateMathTests,DiagramEditorRotationTests}.cs`,
  `Interaction/{SelectionHandlesTests,InteractionControllerHandleTests}.cs`;
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/ArrangeCommandsViewModelTests.cs`

Modified: `Core/Editing/{DiagramEditor,DocumentEdits}.cs`, `Core/Interaction/InteractionController.cs`,
`Desktop/Controls/DiagramCanvas.cs`, `Desktop/ViewModels/{StatusBarViewModel,MainWindowViewModel}.cs`,
`Desktop/Views/MainWindow.axaml`, `Desktop/Extensions/ServiceCollectionExtensions.cs`,
`tests/…/CompositionRootTests.cs`, `docs/roadmap.md`, `docs/plan/FEATURE-6AF2.md`.

## Deviations & follow-ups

- `DocumentEdits.Rotate(doc, ids, Func<double, double>)` carries both editor commands; rotations are
  normalized to `[0, 360)` and rounded to two decimals.
- A handle keeps the offset between the press and its centre, so grabbing it off-centre does not
  make it jump to the pointer.
- The handles' preview starts on the press (a press and release with no move adds no step).
- `Arrange` commands are enabled when any shape is selected; pinned shapes are skipped by the edit.
- Manual checks were not performed in this unattended run; resize under rotation, aspect, snaps,
  the double-click reset and the one-step undo are covered by the Core tests.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Hit order on a left press | Handles before shapes, nearest handle within 7 px | Handles overlap the shape's own edges | Shapes first |
| Edge handle with `Shift` | Ignored (aspect applies to corners only) | The plan limits `keepAspect` to corners | Scaling both sides from an edge |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 357 passed, 0 failed (43 new). Two fix cycles: a test
  named a namespace wrongly; a test expected 45° where the pointer sits at 36.9° (snaps to 30°).
- Doc sweep: nothing documents the Arrange menu; no document edited.
