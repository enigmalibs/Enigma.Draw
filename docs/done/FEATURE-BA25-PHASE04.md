# FEATURE-BA25-PHASE04 — Windows MSI build script

## Summary

One command builds the Windows installer. `packaging/windows/buildmsi.ps1` (and `buildmsi.bat` for a
cmd prompt) runs three steps:

1. It checks that `git`, `dotnet`, `wix` and the vendored worker are present.
2. It runs `git clean -dxf`, then `publish.ps1`.
3. It writes the profile `artifacts/Enigma.Draw.X.Y.Z.msipkg.json` and runs the Enigma.Msi worker,
   which produces `artifacts/Enigma.Draw.X.Y.Z.msi`.

The script is Enigma.GitClient's with this product's identity:

| | |
|---|---|
| Product, install folder, shortcuts | "Enigma Draw", `%ProgramFiles%\Enigma Draw`, on the desktop and in the program menu |
| Manufacturer | "Josué Clément" (built from `[char]0x00E9`: the script stays ASCII) |
| Executable | `[INSTALLDIR]\Enigma.Draw.Desktop.exe`; icon `app.ico` from the publish folder |
| Upgrade code | `45e2ca98-3e0e-477c-8c4b-bd338e963125` — new with this product, fixed from now on |
| Product code | a new GUID per build |
| Scope, compression | `PerMachine`, `None` |

The product version now lives in `Directory.Build.props` (`0.1.0`), the single place the script
reads. It was removed from both csproj files, and the comments that named "the csproj" as its source
were updated.

## Files/modules touched

- Created: `packaging/windows/buildmsi.ps1`, `packaging/windows/buildmsi.bat`
- Modified: `Directory.Build.props`
- Modified: `src/Enigma.Draw.Core/Enigma.Draw.Core.csproj`, `src/Enigma.Draw.Desktop/Enigma.Draw.Desktop.csproj`
- Modified: `src/Enigma.Draw.Core/AppInfo.cs`, `src/Enigma.Draw.Core/ProductVersion.cs` (comments only)
- Modified: `tests/Enigma.Draw.Core.UnitTests/AppInfoTests.cs` (comments, one test renamed),
  `tests/Enigma.Draw.Core.UnitTests/ProductVersionTests.cs` (a comment)
- Created: `tests/Enigma.Draw.Desktop.UnitTests/WindowsInstallerIdentityTests.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/ProductVersionSourceTests.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/DisplayNameConsistencyTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/AssemblyNameConsistencyTests.cs`

## Deviations & follow-ups

- **Tests location:** `WindowsInstallerIdentityTests` is in the Desktop test project, not Core, for the
  same reason as `DisplayNameConsistencyTests` (PHASE02). The version tests are a new class,
  `ProductVersionSourceTests`.
- **Renamed test:** `AppInfoTests.Version_IsTheOneTheCsprojStamped` is now
  `Version_IsTheOneTheBuildStamped`, because the csproj no longer states the version.
- **Not run:** the MSI build. It needs Windows, PowerShell and the WiX CLI, and this machine has none
  of them. The first `buildmsi.bat` run on Windows is its end-to-end check; `docs/RELEASE.md`
  (FEATURE-6024) gives the commands and what to check afterwards.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Extra pins beyond the plan | The script is ASCII; the `.bat` runs the `.ps1` beside it with `Bypass` and passes its exit code on; the worker path exists; one `$UpgradeCode` line | Each is a fact that would fail silently on Windows if broken |
| Version tests | One `<Version>` in `Directory.Build.props` in `X.Y.Z` form; no csproj declares one; `AppInfo.Version` equals it; Core and Desktop carry the same assembly version | The script refuses anything but `X.Y.Z`, and a stray per-project `<Version>` would split the product's number |
| Comment on the upgrade code | "since the first (1.0.0)" | 1.0.0 is the first version that will be built into an MSI (FEATURE-6024) |

## Build/test evidence

Baseline: see `docs/done/FEATURE-20A8.md` (0 warnings, 1015 passing — strict rule).

- First run: the build failed with `xUnit2031` (a `Where` before `Assert.Single`) in the new
  `WindowsInstallerIdentityTests`. **Cycle 1:** used the `Assert.Single(collection, predicate)`
  overload instead.
- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1042 passed, 0 failed. New:
  - `WindowsInstallerIdentityTests` (4): the upgrade code and its use in the profile, the script is
    ASCII, the `.bat` twin, the vendored worker path;
  - `ProductVersionSourceTests` (4);
  - `DisplayNameConsistencyTests.TheWindowsInstallerIsNamedAfterTheProduct`;
  - `AssemblyNameConsistencyTests.TheWindowsInstallerPackagesAndStartsTheExecutableOfTheAssembly`.
- `Enigma.Draw.Desktop.dll` and `Enigma.Draw.Core.dll` both carry `0.1.0+<sha>` (`strings`). The
  `/Project/PropertyGroup/Version` XPath the script uses reads `0.1.0`, which matches its
  `^\d+\.\d+\.\d+$` check (checked with Python's ElementTree).
- Inspection against Enigma.Msi's `docs/guides/model.md`: every profile field the script writes
  (`schemaVersion`, `appName`, `version`, `productId`, `upgradeCode`, `manufacturer`, `scope`,
  `install.installPath`/`releasePath`, `output.outputPath`/`msiFilename` without `.msi`,
  `compression`, `controlPanel.productIcon`, `shortcuts[]` with `shortcutPath`/`shortcutName`/
  `targetPath`/`iconPath`) is in the model. Everything except the names and the upgrade code is
  unchanged from Enigma.GitClient's script.
- `file`: `buildmsi.ps1` ASCII, `buildmsi.bat` CRLF.
- Doc sweep: no prose document covers the version or the Windows build yet (FEATURE-6024 writes them).
