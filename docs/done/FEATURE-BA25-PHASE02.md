# FEATURE-BA25-PHASE02 — Linux installer

## Summary

`packaging/linux/install.sh` installs Enigma Draw for the current user, and `uninstall.sh` removes it
again. They are Enigma.GitClient's scripts with the names changed, so they keep its safeguards:
they refuse to run as root, write only under the XDG directories, swap a staged build into place
(rolling back on failure), and pin `DOTNET_ROOT` in the entry when a framework-dependent build's
runtime is somewhere a launcher would not look.

| What | Where |
|---|---|
| the application | `$XDG_DATA_HOME/enigma-draw` |
| the launcher symlink | `$XDG_BIN_HOME/enigma-draw` |
| the desktop entry, "Enigma Draw" | `$XDG_DATA_HOME/applications/enigma-draw.desktop` |
| the icon, eight sizes | `$XDG_DATA_HOME/icons/hicolor/<N>x<N>/apps/enigma-draw.png` |

The entry's `Exec` ends in `%F`, so diagrams opened from a file manager reach the application. Its
categories are `Graphics;2DGraphics;VectorGraphics;` and its window class is `Enigma.Draw.Desktop`.
`~/.config/Enigma.Draw` (settings and log) is never touched.

## Files/modules touched

- Created: `packaging/linux/install.sh`, `packaging/linux/uninstall.sh` (mode 755)
- Created: `packaging/linux/enigma-draw.desktop.in`
- Created: `packaging/linux/icons/enigma-draw-{16,24,32,48,64,96,128,256}.png`
- Modified: `packaging/linux/publish.sh` (points at `install.sh` again)
- Created: `tests/Enigma.Draw.Desktop.UnitTests/DisplayNameConsistencyTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/AppIconTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/AssemblyNameConsistencyTests.cs`

## Deviations & follow-ups

- **`DisplayNameConsistencyTests` is in the Desktop test project, not Core** (the plan said Core).
  It reads packaging files, as the other consistency tests there do, and uses the same
  `RepositoryRoot` helper. A second copy of that helper in Core would buy nothing.
- **Categories:** `2DGraphics` was added after `desktop-file-validate` hinted that `VectorGraphics`
  should be paired with it.
- **Removed from GitClient's scripts:** the git prerequisite and the former-launcher clause
  (`Enigma.GitClient.App`); neither applies here.
- **Follow-up:** no `.edraw` MIME type is registered (out of scope), so the entry appears under a file
  manager's *Open with other application*, not as the default for `.edraw`.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Sizes in `--help` | "about 37 MB rather than 116 MB" | Measured here: framework-dependent 37 MB, self-contained 116 MB |
| Final hint | `enigma-draw <diagram.edraw> to open one`, ASCII | The app opens the files it is given; ASCII output in any locale |
| A test for the settings folder the scripts name | Added | Both scripts promise to leave `~/.config/Enigma.Draw` alone; the name comes from `AppInfo.AppDataFolderName` |
| Keeping the user's KDE cache out of the dry run | A no-op `kbuildsycoca6` ahead on `PATH` | The script rebuilds the real cache; the test install lived in temporary directories |

## Build/test evidence

Baseline: see `docs/done/FEATURE-20A8.md` (0 warnings, 1015 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1032 passed, 0 failed, green on the first run. New:
  - `AppIconTests`: `install.sh` lists 16 → 256 (eight sizes), `uninstall.sh` the same, and each
    `packaging/linux/icons` PNG is the `.ico`'s frame byte for byte;
  - `AssemblyNameConsistencyTests`: both scripts' `APP_EXE`, and the entry's `StartupWMClass`;
  - `DisplayNameConsistencyTests`: the entry's `Name=` and `GenericName=`, the product's name in both
    scripts, and `~/.config/Enigma.Draw` in both.
- `bash -n` on the three scripts: clean.
- A real run in `XDG_DATA_HOME` / `XDG_BIN_HOME` / `XDG_CONFIG_HOME` under the scratchpad:
  1. `install.sh --from <framework-dependent publish>` exited 0. It installed the application, the
     symlink, the entry and 8 icons, and pinned `DOTNET_ROOT=/home/jo/.dotnet` (the runtime is in
     `$HOME`). `desktop-file-validate` exited 0.
  2. `install.sh` with no options built a self-contained publish (116 MB, `libcoreclr.so` present) and
     replaced the install in place, leaving no staging or `.previous` directory. The entry had no
     `DOTNET_ROOT`, and `desktop-file-validate` exited 0 with no hint.
  3. `uninstall.sh` removed the four items, named the settings folder as left untouched, and exited 0.
     A second run said there was nothing to remove.
  4. `--help` worked for both scripts; `install.sh --bogus` exited 1 with its message.
  The temporary data directory also held `NuGet/` and `AvaloniaUI/`. The `dotnet publish` in step 2
  created them, not the scripts.
- The installed application was not started: that would open a window on the user's desktop.
- Doc sweep: no prose document covers installing yet (FEATURE-6024 writes it). Nothing to update.
