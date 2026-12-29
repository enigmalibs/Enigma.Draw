# FEATURE-6AF2-PHASE04 — Pointer & keyboard interaction

## Summary

Shapes can now be worked with directly. Core's `InteractionController` (one per session, fed plain
`PointerInput`s) selects by click, `Shift`/`Ctrl`+click and rubber band; drags the selection as one
preview committed on release (`Shift` locks the axis, `Esc` aborts); pans with the middle button or
`Space`+drag; nudges with the arrows by 1 / 10 / 50; and exposes the rubber band and the cursor.
`DiagramCanvas` only translates Avalonia events (pointer, arrows, `Delete`/`Backspace`, `Esc`,
`Space`) and paints the band.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Interaction/{Inputs,InteractionController}.cs`
- Tests: `tests/Enigma.Draw.Core.UnitTests/Interaction/InteractionControllerTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Controls/DiagramCanvasInputTests.cs`

Modified: `Core/Editing/DiagramSession.cs` (`Interaction`), `Desktop/Controls/DiagramCanvas.cs`,
`docs/roadmap.md`, `docs/plan/FEATURE-6AF2.md`.

## Deviations & follow-ups

- The middle-button pan of PHASE02 moved from the canvas into the controller; the wheel stays in
  the canvas.
- `InteractionController.IsBusy` was added: losing pointer capture cancels only a gesture under way
  (the canvas releases capture itself after every release, which must not clear the selection).
- A rubber band selects only once dragged past the 3-pixel threshold, so a click on empty space
  near a rotated shape's bounding box does not select it.
- The secondary button is not captured or marked handled, so context menus (`FEATURE-E5C5`) still
  open on its release.
- `Command` (macOS) counts as `Control`. Focus loss releases the `Space` pan key.
- Changing the canvas's session cancels a gesture under way on the old one.
- Manual checks with the sample were not performed in this unattended run; every gesture of the
  acceptance list is covered by `InteractionControllerTests`, and drag, `Delete` and the arrows by
  headless input tests.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Nudge during a drag | Ignored | The drag's preview would be committed mid-gesture | Committing the drag first |
| `Delete` during a gesture | Ignored | Same reason | Cancelling the gesture, then deleting |
| A press while another button's gesture runs | Ignored until that gesture ends | One gesture at a time keeps the state machine small | Restarting |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 314 passed, 0 failed (24 new). One fix cycle: a test
  held `Shift` at the press (which toggles by design) instead of during the move.
- Doc sweep: no document describes canvas input; none edited.
