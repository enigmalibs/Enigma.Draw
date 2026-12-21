# FEATURE-BA25 — Packaging for Windows and Linux

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-21-icons-packaging-release

## Objective

Package Enigma Draw the way Enigma.GitClient is packaged: publish scripts for both platforms, a
per-user Linux installer and uninstaller that put the application in the desktop launcher, and one
command that builds the Windows MSI with a vendored copy of the Enigma.Msi worker.

## Context & constraints

- **The model** is `Enigma.GitClient/packaging/` (read while planning): `linux/publish.sh`,
  `install.sh`, `uninstall.sh`, `enigma-git-client.desktop.in`, `linux/icons/*.png`;
  `windows/publish.ps1`, `publish.bat`, `buildmsi.ps1`, `buildmsi.bat`, `windows/Enigma.Msi.Worker/`;
  tests `AssemblyNameConsistencyTests` (Desktop), `DisplayNameConsistencyTests` and
  `WindowsInstallerIdentityTests` (Core), `AppIconTests` (Desktop).
- **Names:** product `AppInfo.DisplayName` = "Enigma Draw"; assembly and project
  `Enigma.Draw.Desktop`; app id `enigma-draw`; settings and logs in `<ApplicationData>/Enigma.Draw`
  (`~/.config/Enigma.Draw` on Linux, `%APPDATA%\Enigma.Draw` on Windows), never touched by packaging.
- **The app takes files as arguments** (`StartupFiles`): the desktop entry passes them (`%F`).
- **The version** is `<Version>0.1.0</Version>` in both csproj files today; `buildmsi.ps1` reads one
  `<Version>` from `Directory.Build.props`, so PHASE04 moves it there (same value).
- **FEATURE-20A8** provides `Assets/app.ico` (copied to the output and publish folder) and the
  branding PNGs this item installs on Linux.
- **This machine is Linux** with no `pwsh`, `wine` or WiX: the Windows scripts are verified by
  inspection and by the consistency tests; the Linux scripts by `bash -n`, `desktop-file-validate` and
  a real install/uninstall into a temporary `XDG_DATA_HOME` / `XDG_BIN_HOME`.
- `.gitattributes`: `*.sh` LF, `*.bat` CRLF, `*.dll`/`*.exe`/`*.png` binary. `.gitignore` ignores
  `artifacts/`, `[Bb]in/`, `[Rr]elease/`, `x64/`… — the vendored folder must match none of them.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Shape | Four phases: publish, Linux installer, vendored worker, MSI script | One review each; the binaries' provenance is a separate review from a script's logic (GitClient split them the same way) | One phase; folding publish into the installer |
| Scripts' text | Enigma.GitClient's, renamed and adapted (no git prerequisite, files as arguments) | "Like done for Enigma.GitClient"; they are already reviewed and hardened (atomic swap, root refusal, `DOTNET_ROOT` pinning) | Writing new ones |
| Linux icon sizes | Eight: 16 24 32 48 64 96 128 256 | hicolor has these directories; 20 and 40 have none (they ship inside the `.ico`) | All ten; six |
| Desktop entry | `Exec=@EXEC@ %F`, `Categories=Graphics;VectorGraphics;`, `StartupWMClass=Enigma.Draw.Desktop` | The app opens the files it is given; a diagram editor is a vector-graphics tool; Avalonia takes the class from the assembly | No field code; `Office;` |
| MIME type for `.edraw` | Not registered | A shared-mime-info package and Windows file associations are new infrastructure nobody asked for | Registering it now |
| Worker source | Enigma.GitClient's vendored copy (Enigma.Msi 1.7.0, `a7a1bfb`) | Enigma.Msi 1.8.0 and 1.9.0 changed only its desktop app's icons, so it is the current worker; a net472/WixSharp build cannot run on this Linux machine | Building 1.9.0 here |
| Upgrade code | `45e2ca98-3e0e-477c-8c4b-bd338e963125`, generated once while planning | The first MSI of the product: every later MSI must carry it to upgrade in place | A new code per build |
| Version location | `Directory.Build.props`, moved in PHASE04 | `buildmsi.ps1` needs one source; Core and Desktop ship as one application (GitClient did the same) | Reading it from a csproj |
| MSI identity | "Enigma Draw", manufacturer "Josué Clément", `PerMachine`, `%ProgramFiles%\Enigma Draw`, shortcuts on the desktop and the program menu, `Enigma.Draw.X.Y.Z.msi`, compression `None` | Identical to the sibling Enigma apps | — |
| Tests | Consistency tests tying names, sizes and the upgrade code to the code | These are the facts a typo would silently break, in files the compiler never reads | None |

## PHASE01 — Publish scripts

**Branch:** `feature/feature-ba25-phase01-publish-scripts`
**Status:** DONE

### Steps

1. `packaging/linux/publish.sh` (LF, executable): `dotnet publish
   <script dir>/../../src/Enigma.Draw.Desktop -c Release -r linux-x64 -p:PublishReadyToRun=true`,
   with `exec`.
2. `packaging/windows/publish.ps1` (ASCII, comment-based help, `Set-StrictMode`, `exit
   $LASTEXITCODE`) and `publish.bat` (CRLF), both for `win-x64`.
3. Tests — `AssemblyNameConsistencyTests` (Desktop): the assembly is `Enigma.Draw.Desktop`; each
   publish script names `src/Enigma.Draw.Desktop` and `-c Release -r <rid> -p:PublishReadyToRun=true`;
   `app.manifest`'s identity is the assembly's name.
4. Run `packaging/linux/publish.sh` once: it exits 0 and the publish folder holds the launcher and
   `app.ico`.

### Acceptance criteria

- The three scripts exist with the right line endings; `publish.sh` is mode 755 in git.
- `publish.sh` produces `src/Enigma.Draw.Desktop/bin/Release/net10.0/linux-x64/publish/` with
  `Enigma.Draw.Desktop` and `app.ico`.
- Zero build warnings; the whole suite green.

## PHASE02 — Linux installer

**Branch:** `feature/feature-ba25-phase02-linux-installer`
**Status:** DONE

### Steps

1. `packaging/linux/icons/enigma-draw-{16,24,32,48,64,96,128,256}.png` — the branding PNGs, byte for
   byte.
2. `packaging/linux/enigma-draw.desktop.in`: `Name=`/`GenericName=` "Enigma Draw", a comment,
   `Exec=@EXEC@ %F`, `Icon=enigma-draw`, `Categories=Graphics;VectorGraphics;`, keywords,
   `StartupNotify=true`, `StartupWMClass=Enigma.Draw.Desktop`.
3. `packaging/linux/install.sh` and `uninstall.sh` (executable): GitClient's, with `APP_ID`
   `enigma-draw`, `APP_EXE` `Enigma.Draw.Desktop`, the same `ICON_SIZES`, the settings folder
   `~/.config/Enigma.Draw`, no git prerequisite, no former-launcher clause, sizes from a real publish
   in the help text, and the final hint `enigma-draw [file.edraw…]`.
4. Tests:
   - `AppIconTests`: every size `install.sh` installs has its PNG, byte for byte the `.ico`'s frame;
     `uninstall.sh` lists the same sizes;
   - `AssemblyNameConsistencyTests`: both scripts' `APP_EXE`, the entry's `StartupWMClass`;
   - new `DisplayNameConsistencyTests` (Core): the entry's `Name=`/`GenericName=` and both scripts say
     `AppInfo.DisplayName`.
5. Verify: `bash -n`, `desktop-file-validate` on the generated entry, then `install.sh` into a
   temporary `XDG_DATA_HOME`/`XDG_BIN_HOME` (application, symlink, entry, eight icons), a second run
   (upgrade in place), `uninstall.sh` (everything gone), and `--help` for both.

### Acceptance criteria

- Install, reinstall and uninstall behave as above in the temporary directories; nothing is written
  outside them.
- The generated `.desktop` passes `desktop-file-validate`.
- Zero build warnings; the whole suite green.

## PHASE03 — Vendor the Enigma.Msi worker

**Branch:** `feature/feature-ba25-phase03-vendor-msi-worker`
**Status:** TODO

### Steps

1. Copy `Enigma.GitClient/packaging/windows/Enigma.Msi.Worker/*` (21 files, without its README) into
   `packaging/windows/Enigma.Msi.Worker/`.
2. `packaging/windows/Enigma.Msi.Worker/README.md`: what it is, its source (Enigma.Msi `1.7.0`,
   `a7a1bfb`, unchanged through `1.9.0`; copied from Enigma.GitClient's vendored folder), its
   requirements (Windows, .NET Framework 4.7.2, the WiX CLI), the components' licences, how to
   refresh it — naming `artifacts/Enigma.Draw.X.Y.Z.msi`.
3. `.gitignore`: `packaging/windows/Enigma.Msi.Worker/.wixsharp/`.
4. `git check-ignore` lists no vendored file; `git check-attr` shows the binaries binary.

### Acceptance criteria

- Every vendored file is identical to its source (`cmp`).
- No vendored file is git-ignored; `.wixsharp/` is.
- Zero build warnings; the whole suite green.

## PHASE04 — Windows MSI build script

**Branch:** `feature/feature-ba25-phase04-buildmsi-script`
**Status:** TODO

### Steps

1. `Directory.Build.props`: `<Version>0.1.0</Version>` with a comment (one product version for Core
   and Desktop); remove `<Version>` from both csproj files and fix their comments.
2. `packaging/windows/buildmsi.ps1` (ASCII): GitClient's, with `$UpgradeCode =
   '45e2ca98-3e0e-477c-8c4b-bd338e963125'`, `$ProductName = 'Enigma Draw'`, `$Assembly =
   'Enigma.Draw.Desktop'`, the MSI `Enigma.Draw.X.Y.Z.msi`; prerequisites (`git`, `dotnet`, `wix`, the
   worker) checked before `git clean -dxf`.
3. `packaging/windows/buildmsi.bat` (CRLF): runs it with `-ExecutionPolicy Bypass`, passes the exit
   code on.
4. Tests:
   - `WindowsInstallerIdentityTests` (Core): the upgrade code is pinned;
   - `DisplayNameConsistencyTests`: `$ProductName` is `AppInfo.DisplayName`;
   - `AssemblyNameConsistencyTests`: `$Assembly` is the assembly's name;
   - the version: `Directory.Build.props` holds the only `<Version>`, in `X.Y.Z` form, and
     `AppInfo.Version` reports it.
5. Verify by inspection (no PowerShell here): every path and name, the profile's fields against
   Enigma.Msi's model (`docs/guides/model.md`), and that `buildmsi.ps1` is pure ASCII.

### Acceptance criteria

- The script and its twin exist, ASCII / CRLF respectively; the tests pin the upgrade code, the
  product name, the assembly and the single version.
- `AppInfo.Version` still reports `0.1.0`.
- Zero build warnings; the whole suite green.

## Out of scope

- Running the MSI build (needs Windows and WiX) — the user runs it; `docs/RELEASE.md` (FEATURE-6024)
  says how.
- A `.edraw` MIME type and Windows file association.
- macOS packaging; Flatpak, AppImage, `.deb` or `.rpm` packages.
