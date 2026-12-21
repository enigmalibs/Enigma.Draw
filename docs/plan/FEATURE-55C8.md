# FEATURE-55C8 — Marquee prefers shapes over connectors

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-55c8-marquee-prefers-shapes`
**Run:** feature/2026-12-21-creation-modes-fonts-selection

## Objective

A rubber-band (marquee) selection that touches shapes **and** connectors selects only the shapes; one
that touches only connectors selects those connectors.

## Context & constraints

- `InteractionController.OnPointerReleased` ends a marquee with
  `HitTester.ElementsIn(document, band)` — every shape whose box touches the band, then every
  connector whose route crosses it — and selects them (unioned with the previous selection when the
  drag started with `Shift`/`Ctrl`).
- `HitTester.ElementsIn` is also a general query; the preference is a selection policy.
- `ShortcutCatalog` describes the gesture ("Select the shapes in the rectangle").

## Decisions

| Decision | Rationale |
|---|---|
| The rule applies to what the band touches; `Shift`/`Ctrl` then unions it with the previous selection | The draft's rule is about the rectangle's content; additive selection keeps working |
| The touch semantics of `ElementsIn` are kept | The draft changes the shape/connector preference, not the hit test |
| The policy lives in a new `HitTester.MarqueeSelection` (shapes if any, else connectors) | One tested function; `ElementsIn` stays a plain query |
| `Ctrl+A` still selects shapes and connectors | Not a marquee |

## Steps

1. `HitTester.MarqueeSelection(DiagramDocument, Rect2D)`: the shapes `ElementsIn` returns when there
   is at least one, else its connectors.
2. `InteractionController`: the marquee release uses it.
3. `ShortcutCatalog` (Canvas): "Drag on empty canvas" → "Select the shapes in the rectangle, or its
   connectors when it holds no shape".
4. Tests — Core `HitTesterTests`: shapes + connectors → shapes only; connectors only → connectors;
   nothing → empty. `InteractionControllerTests`: a marquee over two shapes and their connector selects
   the two shapes; a marquee crossing only the connector selects it; `Shift`-marquee over a connector
   adds it to the selected shapes.

## Acceptance criteria

- Dragging a band around shapes and connectors selects only the shapes.
- Dragging a band that touches only connectors selects them.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Enclosure-only (fully inside) selection, `Alt` to force connectors, changing `Select All`.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| FEATURE or BUG | FEATURE | The draft asks for a behaviour change, not a fix | BUG |
| Additive (`Shift`) marquee | Filter the band's content, then union with the previous selection | Keeps the rule local to what the band touched | Filtering the union (would drop previously selected connectors) |
| Where the rule lives | `HitTester.MarqueeSelection` | Testable on its own; `ElementsIn` keeps its meaning | Inline in the controller |
