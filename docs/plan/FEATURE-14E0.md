# FEATURE-14E0 — Shortcuts reference & About dialog

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-14e0-shortcuts-about`
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Add the *Help* menu: a keyboard and mouse reference — the modifier behaviours (`Shift` to snap a
rotation, `Space` to pan, `Ctrl`/`Shift` with the arrows) cannot be discovered from the menus — and
an About dialog showing the product name, version and copyright.

## Context & constraints

- Last item of the first version; builds on all the others, whose shortcuts it lists.
- Source reused (read-only): `../Enigma.TextEditor` @ `097a1c3`, under `src/Enigma.TextEditor.Desktop/`
  — `Services/IAboutDialogService.cs`, `AboutDialogService.cs`, `ViewModels/AboutViewModel.cs`,
  `Views/AboutView.axaml(.cs)` are ported with the namespace renamed; `Services/IHelpDialogService.cs`
  and `HelpDialogService.cs` are the model for the shortcuts dialog (same `Task ShowAsync()` shape),
  but its view and ViewModel are new — the sibling's `HelpView` / `HelpViewModel` are not ported.
- `AppInfo` (`DisplayName`, `Version`, `BuildSha`, `Copyright`) exists since `FEATURE-0407`.
- The reference is data (`ShortcutCatalog`), and a test ties it to the window's real key bindings
  so it cannot go stale silently.

## Decisions

| Decision | Rationale |
|---|---|
| Both dialogs are shown in the window's `ContentDialog` host | The house pattern; no secondary window |
| The reference is a static catalog in the Desktop project, grouped File / Edit / View / Arrange / Canvas | It mixes key bindings with mouse gestures the framework knows nothing about |
| A test compares the catalog with `MainWindow.KeyBindings` | The only way a hand-written list stays true |
| `F1` opens the reference | The usual help key, as in the sibling |

## Steps

1. `ViewModels/ShortcutCatalog`: `ShortcutEntry(string Keys, string Action)`,
   `ShortcutGroup(string Name, IReadOnlyList<ShortcutEntry> Entries)`, `static
   IReadOnlyList<ShortcutGroup> Groups`:
   - **File** — every *File* menu shortcut (`Ctrl+N`, `Ctrl+O`, `Ctrl+S`, `Ctrl+Shift+S`, `Ctrl+W`,
     `Ctrl+Tab`, `Ctrl+Shift+Tab`);
   - **Edit** — `Ctrl+Z`, `Ctrl+Y` / `Ctrl+Shift+Z`, `Ctrl+X`, `Ctrl+C`, `Ctrl+V`, `Ctrl+D`,
     `Delete`, `Ctrl+A`, `Ctrl+Shift+C` (copy as PNG), `F2` (edit text);
   - **View** — `Ctrl++`, `Ctrl+-`, `Ctrl+0`, `Ctrl+1`, `Ctrl+Home`, `F1`;
   - **Arrange** — `Ctrl+Shift+F`, `Ctrl+Shift+B`, `Ctrl+L`, `Ctrl+R`, `Ctrl+Shift+R`;
   - **Canvas** — the gestures: click / `Shift`+click / drag on empty canvas (select); drag (move),
     `Shift` while dragging (one axis); arrows, `Shift`+arrows, `Ctrl`+arrows (move by 1 / 10 / 50);
     handles (resize), `Shift` (keep proportions); rotate handle, `Shift` (15° steps), `Ctrl`
     (5° steps), double-click it (back to 0°); `Ctrl`+wheel (zoom), wheel and `Shift`+wheel
     (scroll), middle-drag or `Space`+drag (pan); drag from a shape's connection handle (connect);
     double-click (edit text; in a class: `Enter` next row, `Tab` other compartment); right-click
     or the `Menu` key (context menu); `Esc` (cancel / deselect).
2. `ViewModels/ShortcutsViewModel` (transient, obtained through a registered
   `Func<ShortcutsViewModel>`): `Groups`. `Views/ShortcutsView.axaml`
   (`x:DataType="vm:ShortcutsViewModel"`): a scrollable list (at most 480 px high), each group a
   heading in `EnigmaForegroundSecondaryBrush` and a two-column grid — keys in a `Border` chip
   (`EnigmaSurfaceBrush` background, `EnigmaBorderSubtleBrush` border, corner radius 4), the action
   beside it in `EnigmaForegroundBrush`. All brushes as `DynamicResource`.
3. `IHelpDialogService` / `HelpDialogService` (needs `IContentDialogService`,
   `Func<ShortcutsViewModel>`): `Task ShowAsync()` — the view in the content dialog, title
   "Keyboard & mouse", close button "Close".
4. `AboutViewModel`, `AboutView`, `IAboutDialogService` / `AboutDialogService` — ported; title
   "About Enigma Draw"; shows `AppInfo.DisplayName`, "Version {Version}" (with `({BuildSha})` when
   there is one) and the copyright line, hidden when empty.
5. `MainWindowViewModel`: `ShortcutsCommand`, `AboutCommand` (`AsyncRelayCommand`s over the two
   services). `MainWindow.axaml`: *Help* menu — Keyboard & Mouse `F1`, separator, About Enigma Draw;
   key binding `F1`. Register the services and view-models in `AddShell()`.
6. Tests — Desktop: `ShortcutCatalogTests` (no empty group; no duplicate key text within a group;
   **every gesture in `MainWindow.KeyBindings` appears in the catalog**, comparing normalized
   gestures, with `OemPlus`/`Add` and `OemMinus`/`Subtract` treated as `+` and `-`),
   `AboutViewModelTests` (version line with and without a build SHA), `CompositionRootTests`
   extended with the new registrations, headless `HelpDialogTests` (`F1` opens a dialog listing the
   five groups).

## Acceptance criteria

- Build with 0 warnings; all tests pass.
- *Help → Keyboard & Mouse* (or `F1`) shows the grouped reference, readable in both themes, and
  closes with `Esc` or *Close*.
- *Help → About Enigma Draw* shows the name, version `0.1.0` and the copyright.
- Adding a key binding to `MainWindow` without listing it makes `ShortcutCatalogTests` fail.

## Out of scope

- Customizable shortcuts, a searchable command palette, online help, a first-run tour, the README
  and release notes (written at release time).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Is a Help menu in scope? | Yes, as the last and smallest item | The draft's modifier-key behaviours are invisible otherwise; a menu bar "like the text editor" has one | Leaving shortcuts to a README nobody opens |
| Generated or hand-written reference | Hand-written catalog, checked against the key bindings by a test | Mouse gestures cannot be generated; the test covers what can drift | Reflecting over the menus at run time |
| One item or a phase of another | Its own single-phase item | It depends on every other item's shortcuts and can be built — or dropped — independently | A late phase of `FEATURE-0407`, blocking that item's completion |
