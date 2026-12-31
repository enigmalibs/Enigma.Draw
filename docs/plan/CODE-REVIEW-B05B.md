# CODE-REVIEW-B05B — [Medium] Interaction controller too big

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-b05b-split-interaction`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

The interaction controller hands its connector gestures to a class of their own.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Core/Interaction/InteractionController.cs`

**Why it matters** — 1,220 lines, 554 of them statements: selection, moving, resizing, placement, panning and two connector gestures share one class and its fields, so a change to one risks the others.

**Evidence** — counted without comments and braces; every other class is under 340.

**Recommended fix** — move the connector gestures out.

**Rule** — review-standards `reference/solid.md` *God class*.

## Steps

1. Move drawing a connector, dragging an end, the drop target and the preview into `ConnectorGestures`.
2. Keep the controller's public surface.

## Acceptance criteria

- The controller is under 400 statements and its public surface unchanged.
- No test needs a change.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Classes that are long only through documentation comments.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How far to split | The connector gestures | They are the largest part with a state of its own | One class per gesture, a rewrite just before a release |
