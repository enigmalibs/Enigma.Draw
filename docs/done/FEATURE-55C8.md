# FEATURE-55C8 — Marquee prefers shapes over connectors

## Summary

A rubber band (marquee) now selects the shapes it touches whenever it touches at least one, and the
connectors it touches only when it holds no shape. A band around two shapes and their connector
selects the two shapes; a band that crosses only a connector selects it. With `Shift`/`Ctrl`, the
band's choice is added to the previous selection, as before. The touch semantics are unchanged
(a shape's box or a connector's route touching the band), and `Select All` still takes everything.

The policy is one function, `HitTester.MarqueeSelection`, used by the controller on marquee release.
`HitTester.ElementsIn` stays a plain query.

## Files/modules touched

Created:
- `tests/Enigma.Draw.Core.UnitTests/Interaction/InteractionControllerMarqueeTests.cs`

Modified:
- `src/Enigma.Draw.Core/Editing/HitTester.cs`
- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ShortcutCatalog.cs`
- `tests/Enigma.Draw.Core.UnitTests/Connectors/HitTesterConnectorTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-55C8.md`

## Deviations & follow-ups

- **Test file.** The controller tests went into a new `InteractionControllerMarqueeTests`, with
  connectors in its document, rather than into `InteractionControllerTests`, whose document has
  none.
- **Manual check.** Not performed in this unattended run. The gesture is covered end to end through
  the controller.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A band touching a shape and only the end of a connector | Selects the shape | The rule is "any shape wins", whatever part of the connector is touched | Counting only fully enclosed connectors |

## Build/test evidence

Baseline: see `docs/done/FEATURE-B2E9-PHASE01.md` (0 warnings, 798 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 904 passed, 0 failed. 6 new:
  - `HitTester.MarqueeSelection` (shapes win, connectors alone, empty);
  - 5 controller tests: shapes over their connector, connector only, shape plus a connector end,
    `Shift` union, empty band.
- **1 fix cycle.** A new test expected the shapes in the wrong order (they come back in document
  order); the test was corrected.
- Doc sweep: the in-app reference (`ShortcutCatalog`) has the new wording. No prose document
  describes the marquee.
