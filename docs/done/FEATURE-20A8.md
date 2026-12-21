# FEATURE-20A8 — Application icon

## Summary

Enigma Draw now has its own icon, from `Branding/Apps/final3/draw/` (Branding commit `306f5cb`):

- `Assets/app.ico` (ten 32-bit PNG frames, 16 → 256) is the executable's `ApplicationIcon` on Windows
  and the main window's `Icon` (taskbar, title bar, Alt+Tab; what Linux uses);
- `Assets/app-256.png`, the icon's largest frame, replaces the stand-in `FlowArrow` glyph in the
  About dialog, at 96 × 96 as in Enigma.GitClient, with the accessible name "Enigma Draw";
- `app.ico` is copied beside the executable in the build output and the publish folder, for
  shortcuts, launchers and the MSI to point at;
- the two SVG masters are kept in `packaging/icon/`, their generator comments verbatim.

## Files/modules touched

- Created: `src/Enigma.Draw.Desktop/Assets/app.ico`
- Created: `src/Enigma.Draw.Desktop/Assets/app-256.png`
- Created: `packaging/icon/enigma-draw.svg`
- Created: `packaging/icon/enigma-draw-small.svg`
- Modified: `src/Enigma.Draw.Desktop/Enigma.Draw.Desktop.csproj`
- Modified: `src/Enigma.Draw.Desktop/Views/MainWindow.axaml`
- Modified: `src/Enigma.Draw.Desktop/Views/AboutView.axaml`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/AppIconTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/MainWindowTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/HelpDialogTests.cs`

## Deviations & follow-ups

- None from the plan. The About view no longer uses Enigma.Icons, so its `ei` namespace is gone;
  the package stays referenced (the palette, menus and icon shapes use it).
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the window-icon and About-image tests live | `MainWindowTests` and the existing About test in `HelpDialogTests` | Beside the tests of the same views; `AppIconTests` keeps to the files |
| What the About test checks | An `Image` named `AppIcon` whose source is a 256 × 256 bitmap, drawn 96 wide | Proves the PNG loads from the resources, not merely that an element exists |

## Build/test evidence

**Run baseline** (taken on `feature/2026-12-21-icons-packaging-release` after the planning commit,
`61c0048`, and cited by the run's later done docs): `dotnet build Enigma.Draw.slnx --no-incremental`
0 warnings, 0 errors; `dotnet test --solution Enigma.Draw.slnx` 1015 passed, 0 failed — the strict
rule applies.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1019 passed, 0 failed, green on the first run. New:
  - `AppIconTests`: ten square 32-bit RGBA PNG frames 16 → 256; `app-256.png` is the largest frame
    byte for byte and decodes to 256 × 256; `app.ico` sits in the output directory byte for byte;
  - `MainWindowTests.TheWindow_CarriesTheApplicationIcon`;
  - `HelpDialogTests.About_ShowsTheNameVersionAndCopyright` now checks the About picture.
- The copies were checked with `cmp` against the Branding files.
- Doc sweep: `README.md` holds only its title and `docs/file-format.md` does not mention the icon;
  nothing to update.
