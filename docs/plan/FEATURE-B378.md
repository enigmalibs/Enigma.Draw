# FEATURE-B378 — Icon picker sized to the window

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-b378-icon-picker-window-size`
**Run:** feature/2026-12-21-uml-panels-connector-ends

## Objective

The *Choose an icon* dialog takes **75 % of the window's width and height**, following the window
while it is open, and its icon grid fills that space — instead of a fixed 460 × 360 list.

## Context & constraints

- `IconPicker.PickAsync` shows `IconPickerView` in the window's shared `ContentDialog` host
  (`MainWindow.axaml`: `DialogMinWidth="360"`, `DialogMaxWidth="860"`, `DialogMaxHeight="640"`).
- `IconPickerView`: a `StackPanel` with `Width="460"`, the `ListBox` `460 × 360`.
- Enigma.Avalonia.Desktop's `ContentDialog` has `DialogWidth` / `DialogHeight` / min / max size
  properties; `ShowAsync` resets content and buttons but **not** the size properties, so a size set
  for one dialog must be restored for the next (About, shortcuts, messages).

## Decisions

| Decision | Rationale |
|---|---|
| 75 % of the window's client width and height | The middle of the requested 70–80 % |
| Follows window resizes while open | "A percentage of the window", not a snapshot |
| Only the icon picker is resized; the host's sizes are restored after it closes | Message boxes and About stay compact |
| The view lays out in a `Grid` (`Auto,*,Auto`): search row, icon grid filling the rest, summary | More icons visible per screen |

## Steps

1. `IconPicker.PickAsync`: before showing, remember the host's size properties; size the dialog to
   75 % of the host's (window's) bounds — width and height, the max sizes lifted to fit — and track
   the host's `Bounds` while open; restore everything in `finally`. The sizing logic in a small,
   testable helper (`IconPickerSizing` or equivalent: window size → dialog size, with a floor at the
   host's minimums).
2. `IconPickerView.axaml`: no fixed width or height; a `Grid` whose middle row holds the `ListBox`,
   stretched. If the dialog's template does not stretch its content (content inside a scroll
   viewer), the view's height is set from the dialog height less the card's chrome — verified by
   the headless test below.
3. Tests — Desktop: the sizing helper (75 % of 1200 × 800 → 900 × 600; small window floors at the
   minimums); headless: picking in a 1200 × 800 window gives a card between 70 % and 80 % of each
   dimension with the icon list taking most of it; after the pick the host's size properties are
   back to their XAML values.

## Acceptance criteria

- On a 1200 × 800 window the icon dialog is about 900 × 600, its grid filling it; resizing the window
  while it is open resizes it.
- Other dialogs keep their former size.
- Build with 0 new warnings; all tests pass.

## Out of scope

- Resizing the dialog by dragging its edges; remembering a size; changes to other dialogs.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Percentage | 75 % of each dimension | Middle of the 70–80 % asked | 70 % / 80 % |
| Follow resizes | Yes, while open | A percentage of the window, as asked | Fixed at opening |
| Scope | Icon picker only; host sizes restored | Small dialogs stay small | Every dialog at 75 % |
