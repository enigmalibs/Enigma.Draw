# FEATURE-20A8 — Application icon

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-20a8-app-icon`
**Run:** feature/2026-12-21-icons-packaging-release

## Objective

Give Enigma Draw its application icon everywhere the application shows or ships one: the window's
icon (taskbar, title bar, Alt+Tab), the Windows executable's icon in Explorer, the About dialog's
picture in place of the stand-in `FlowArrow` glyph, and a copy of the `.ico` beside the executable for
shortcuts, launchers and installers to point at.

## Context & constraints

- **The artwork** is in `Branding/Apps/final3/draw/` (sibling repository, commit `306f5cb`):
  - `enigma-draw.ico` — ten 32-bit PNG frames, 16, 20, 24, 32, 40, 48, 64, 96, 128, 256, each byte
    for byte the matching `png/enigma-draw-N.png` (checked while planning);
  - `enigma-draw.svg` (master for 40 px and up) and `enigma-draw-small.svg` (16 to 32 px), whose
    header comments name the generator (`python3 Branding/Apps/export.py final3`).
- **Today:** `Enigma.Draw.Desktop.csproj` has no `ApplicationIcon` and no `Assets/` folder;
  `MainWindow.axaml` has no `Icon`; `AboutView.axaml` shows `<ei:Icon x:Name="AppIcon"
  Kind="FlowArrow" Size="72" …>`. The application has one `Window` — every dialog is a content
  dialog inside it — and no splash screen.
- **House precedent** (Enigma.GitClient): `Assets/app.ico` as `ApplicationIcon` and the windows'
  `Icon`; `Assets/app-256.png` for the About dialog at 96 × 96 (which frame Skia picks out of an
  `.ico` is unspecified); `<AvaloniaResource Include="Assets/**" />`; `app.ico` copied to the output
  directory; `packaging/icon/` holds the SVG masters; `AppIconTests` pins frames and copies.
- Desktop tests run headless through `HeadlessAvaloniaFixture` / `HeadlessCollection`.

## Steps

1. Copy, byte for byte:
   - `enigma-draw.ico` → `src/Enigma.Draw.Desktop/Assets/app.ico`;
   - `png/enigma-draw-256.png` → `src/Enigma.Draw.Desktop/Assets/app-256.png`;
   - `enigma-draw.svg`, `enigma-draw-small.svg` → `packaging/icon/` (the masters, comments verbatim).
2. `Enigma.Draw.Desktop.csproj`: `<ApplicationIcon>Assets/app.ico</ApplicationIcon>` (commented:
   Windows-only, the executable's icon), `<AvaloniaResource Include="Assets/**" />`, and
   `<None Update="Assets/app.ico" CopyToOutputDirectory="PreserveNewest" TargetPath="app.ico" />`.
3. `MainWindow.axaml`: `Icon="/Assets/app.ico"`.
4. `AboutView.axaml`: the `ei:Icon` becomes `<Image x:Name="AppIcon" Source="/Assets/app-256.png"
   Width="96" Height="96" …>` with `AutomationProperties.Name="Enigma Draw"`; drop the then-unused
   `ei` namespace.
5. Tests (Desktop):
   - `AppIconTests`: the `.ico` holds ten square 32-bit PNG frames 16 → 256; `app-256.png` is its
     largest frame byte for byte and decodes to 256 × 256; `app.ico` sits in the output directory
     byte for byte;
   - the main window has an icon; the About dialog shows the application image (an `Image` named
     `AppIcon` with a 256 × 256 bitmap).

## Acceptance criteria

- The four destinations hold the branding files byte for byte.
- The window carries the icon, the About dialog shows the PNG at 96 px, and the build output has
  `app.ico` beside `Enigma.Draw.Desktop`.
- `dotnet build Enigma.Draw.slnx` has zero warnings and `dotnet test --solution Enigma.Draw.slnx` is
  green, the new tests included.

## Out of scope

- The Linux PNG copies and their installation (FEATURE-BA25 PHASE02).
- A splash screen; icons inside the UI (palette, menus).
- The version and the release notes (FEATURE-6024).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which `.ico` | The branding one, all ten frames, unchanged | Windows picks the exact frame at 125 %/150 % (20, 40); the file is the designer's output | Re-packing to fewer sizes |
| About picture | `app-256.png` at 96 × 96 | Same as Enigma.GitClient's About view — the About view's comment says the Enigma apps introduce themselves alike; Skia's frame choice in an `.ico` is unspecified | The `.ico`; keeping the 72 px glyph size |
| Where the masters go | `packaging/icon/` | Enigma.GitClient's layout; the Linux PNGs sit beside them in `packaging/linux/icons/` later | `src/…/Assets` (would be embedded as resources for nothing) |
| Copy of `app.ico` in the output | Yes, as `app.ico` | The MSI's shortcuts and Control Panel entry point at it (PHASE04 of FEATURE-BA25) | Extracting it at packaging time |
| Tests | Frames, About copy, output copy, window icon, About image | The copies are hand-made from another repository; these pin what a regeneration must keep | No tests (a wrong copy would go unnoticed) |
