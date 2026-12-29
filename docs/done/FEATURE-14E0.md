# FEATURE-14E0 — Shortcuts reference & About dialog

## Summary

The menu bar gains a *Help* menu with two entries:
- *Keyboard & Mouse* (`F1`) shows a grouped reference: File, Edit, View, Arrange, and the Canvas
  gestures and modifier keys the menus cannot show;
- *About Enigma Draw* shows the product name, its version (and build revision, when the build has
  one) and the copyright.

Both open in the window's `ContentDialog` and close with *Close* or `Esc`.

The reference is `ShortcutCatalog`, written by hand. A test reads the window's real `KeyBindings`
and fails when one is missing from the catalog.

## Files/modules touched

Created:
- `src/Enigma.Draw.Desktop/ViewModels/{ShortcutCatalog,ShortcutsViewModel,AboutViewModel}.cs`
- `src/Enigma.Draw.Desktop/Views/{ShortcutsView,AboutView}.axaml(.cs)`
- `src/Enigma.Draw.Desktop/Services/{IHelpDialogService,HelpDialogService,IAboutDialogService,AboutDialogService}.cs`
- Tests: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/{ShortcutCatalogTests,AboutViewModelTests}.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Views/HelpDialogTests.cs`

Modified:
- `src/Enigma.Draw.Desktop/ViewModels/MainWindowViewModel.cs`
- `src/Enigma.Draw.Desktop/Views/MainWindow.axaml`
- `src/Enigma.Draw.Desktop/Extensions/ServiceCollectionExtensions.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/CompositionRootTests.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-14E0.md`

## Deviations & follow-ups

- **About port.** The About view is ported from `Enigma.TextEditor` @ `097a1c3` with three changes:
  - The project has no image asset, so the 96-pixel PNG icon is replaced by a Phosphor
    `FlowArrow` icon.
  - Version and build share one selectable line, as the plan states it.
  - The dialog has the plan's title, "About Enigma Draw".
- **About testability.** `AboutViewModel` takes its four values through a constructor; the
  parameterless one reads `AppInfo`. This lets the version line be tested with and without a SHA.
- **Focus for Esc.** The reference's scroll area takes the focus when it loads. The library's
  dialog closes on `Esc` only when the key reaches it, and its default button only changes styling.
  This also lets the arrow keys scroll the list.
- **Gesture names in the test.** The coverage test writes `OemPlus`/`Add` as `+`, `OemMinus`/
  `Subtract` as `-`, and the number row as digits. Alternatives in the catalog are separated by
  ` / `.
- **Registrations checked.** `CompositionRootTests` also checks the registrations of the earlier
  items of this run: `UmlCommandsViewModel`, `ExportCommandsViewModel`, `IExportService` and
  `PngRenderer`.
- **Manual check.** Not performed in this unattended run (no look in both themes). Every brush in
  the two views is a `DynamicResource` `Enigma*` key.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The About icon | Phosphor `FlowArrow` at 72 px | No raster asset exists yet; an icon from the house pack | Adding a PNG asset |
| Where the help dialog's focus goes | Its scroll area, on load | Esc closes, arrows scroll, nothing is pre-selected | Focusing the Close button through the template |
| Help menu placement | Last, after Settings | Desktop convention | Inside Settings |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 798 passed, 0 failed (21 new).
- Two fix cycles, both for `Esc` in `HelpDialogTests`. Cycle 1 made *Close* the default button,
  which only changes its style. Cycle 2 has the reference take the focus when it loads.
- Doc sweep: no document lists the menus or shortcuts, so none was edited. The README is a
  one-line title.
