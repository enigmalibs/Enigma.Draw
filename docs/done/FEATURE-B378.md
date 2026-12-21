# FEATURE-B378 — Icon picker sized to the window

## Summary

The "Choose an icon" dialog used to be a fixed 460 × ~420 px box inside the shared content dialog. It
now takes 75 % of the window's width and height (900 × 600 in a 1200 × 800 window) and follows the
window while it is open. The search row and the summary stay put, and the icon grid fills the rest.

- `IconPickerSizing.DialogSize` (new, internal): 75 % of each side, in whole pixels, never under the
  dialog's minimums.
- `IconPicker.PickAsync` saves the host dialog's six size properties, sizes the card from the window
  and lifts the maxima, refits it on each change to the window's `Bounds`, and puts everything back in
  `finally`. The other dialogs keep the sizes from `MainWindow.axaml`.
- `IconPickerView` has no fixed size: a `Grid` (`Auto,*,Auto`) whose middle row is the list. The dialog
  template shows content in a vertical `ScrollViewer` (checked in Enigma.Avalonia 1.3.0's
  `ContentDialog.axaml`), so the view takes that viewer's height when inside one. Only the icons
  scroll.

## Files/modules touched

- Created: `src/Enigma.Draw.Desktop/Services/IconPickerSizing.cs`
- Modified: `src/Enigma.Draw.Desktop/Services/IconPicker.cs`
- Modified: `src/Enigma.Draw.Desktop/Views/IconPickerView.axaml`
- Modified: `src/Enigma.Draw.Desktop/Views/IconPickerView.axaml.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Services/IconPickerSizingTests.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Services/IconPickerDialogTests.cs`

## Deviations & follow-ups

- The view has a floor of `MinWidth 320` / `MinHeight 240`, so it stays usable if it is ever hosted
  without a size.
- Follow-up (library): `ContentDialogService` does not reset the size properties between dialogs.
  A per-dialog size option in Enigma.Avalonia.Desktop would make the save-and-restore here
  unnecessary.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What "the window" is | The dialog's `TopLevel` client bounds | The host dialog is hidden (unmeasured) until it opens |
| Filling the height inside the template's scroll viewer | The view takes the viewer's height (code-behind, whole pixels) | A star row inside a scroll viewer gets infinite height; a `$parent` binding might walk the logical tree, which skips the template |
| Restoring the shared dialog sizes | Save all six, restore in `finally` | Holds even when the pick throws or is dismissed |

## Build/test evidence

Baseline: see `docs/done/FEATURE-AEFA-PHASE01.md` (0 warnings, 904 passing — strict rule).

- `dotnet build Enigma.Draw.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 958 passed, 0 failed. New: sizing (75 %, whole pixels,
  minimum floors, unmeasured window); headless in the real window: a 1200 × 800 window gives a card
  within 70–80 % of each side, with the list over 60 % of its height and 85 % of its width. Resizing to
  1000 wide makes the card 750. Dismissing returns null, and the six size properties are back to
  their XAML values. The existing `IconPickerViewTests` (standalone view) still pass.
- Doc sweep: no prose document describes the icon dialog's size; nothing to update.
