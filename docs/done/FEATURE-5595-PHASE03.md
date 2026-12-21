# FEATURE-5595-PHASE03 — Distribute & regroup connection points

## Summary

A shape's context menu, and the *Arrange* menu, gain **Connection Points** → *Distribute Evenly*,
*Regroup in the Middle*, *Automatic*. Each acts on every connector end attached to the selected
shapes (pinned ones included), as one undo step.

- `ConnectionPointArrangement` and `ConnectionPointOperations.Arrange` (pure, Core). Each end counts
  on the side it meets now; an automatic end counts on the side it faces, resolved as routing does.
  Per shape and side:
  - Distribute orders the ends by where their other end lies along the side (no crossings) and
    places them at `(i + 1) / (n + 1)`. The middle one, or a lone end, takes the side's usual anchor
    (no position).
  - Regroup puts every end at its side's middle.
  - Automatic gives every end back `Auto`.
  - The first two fix the side. An unchanged document is returned as the same instance, so there is
    no empty undo step.
- `DiagramEditor.ArrangeConnectionPoints(mode)` and `HasConnectionPoints`.
- `ArrangeCommandsViewModel`: `DistributeConnectionPointsCommand`, `RegroupConnectionPointsCommand`,
  `ResetConnectionPointsCommand`, enabled while a connector meets a selected shape.

## Files/modules touched

- Created: `src/Enigma.Draw.Core/Editing/ConnectionPointOperations.cs`
- Modified: `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`
- Modified: `src/Enigma.Draw.Desktop/ViewModels/ArrangeCommandsViewModel.cs`
- Modified: `src/Enigma.Draw.Desktop/Views/DiagramView.axaml`
- Modified: `src/Enigma.Draw.Desktop/Views/MainWindow.axaml`
- Created: `tests/Enigma.Draw.Core.UnitTests/Editing/ConnectionPointArrangementTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/ArrangeCommandsViewModelTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/ContextMenuTests.cs`

## Deviations & follow-ups

- The submenu is *Connection Po_ints* (access key **I**), not *Connection _Points*: **P** is taken by
  *Add O_peration* in the shape menu. The same header is used in *Arrange* for consistency.
- The pure edit lives in a new `ConnectionPointOperations` beside `ArrangeOperations`, which keeps the
  enum and the logic together.
- Pre-existing: the shape menu's *_Align* and *Add _Attribute* share the access key **A** (unchanged).
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| "Where the other end lies" | Its shape's centre, or its free point, in the shape's frame | The reference routing already aims at; stable while ends move |
| Ties in the order | The connectors' order (stable sort) | Deterministic |
| The middle position | `null` rather than 0.5 | Same point; keeps files lean and matches the middle snap of PHASE02 |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1015 passed, 0 failed; green on the first run. New:
  - Core: distribute order and positions (0.25 / middle / 0.75), one undo, a repeat changes nothing,
    regroup, automatic restores the original ends, sides arranged separately with a fixed end
    counted on its side, both ends between two selected shapes, `HasConnectionPoints`.
  - Desktop: command enablement and execution.
  - Headless: the shape menu's *Connection Points* entries, disabled without a connector, then
    enabled and acting once one meets the shape.
- Doc sweep: no prose document lists the menus; nothing to update.
