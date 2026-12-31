# CODE-REVIEW-B05B — [Medium] Interaction controller too big

## Summary

`InteractionController` still decides which gesture a press starts and when it ends, but no longer carries
them all out. Three classes, internal to the core, took over:

- `ConnectorGestures`: drawing a connector, dragging an end, the target, the preview, the handles that start them
- `ShapeHandleGestures`: the handles of the selected shape, resizing and rotating
- `TextEditTargets`: which text a double-click, F2 or "add a row" edits

| | Before | After |
|---|---|---|
| Lines | 1,220 | 915 |
| Lines of code, without comments, braces and usings | 554 | 397 |

Behaviour is unchanged.

## Files/modules touched

- Created: `src/Enigma.Draw.Core/Interaction/ConnectorGestures.cs`,
  `src/Enigma.Draw.Core/Interaction/ShapeHandleGestures.cs`,
  `src/Enigma.Draw.Core/Interaction/TextEditTargets.cs`
- Modified: `src/Enigma.Draw.Core/Interaction/InteractionController.cs`

## Deviations & follow-ups

- The plan moved the connector gestures only. That left the controller above the 400 lines the plan asks for,
  so the shape handles and the choice of text moved too.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the parts tell that the overlay changed | A callback given at construction | One listener, always the controller |
| Visibility | Internal | They are parts of the controller, not a new API |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1092 passed (Core 737, Desktop 355).
- No test changed. The public members were compared with those of the previous version: the same.
- Hovering 5,000 shapes takes as long as before the split (15 ms).
