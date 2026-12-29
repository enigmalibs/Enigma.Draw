# FEATURE-6024 — Release 1.0.0

## Summary

Enigma Draw is at **1.0.0**:

- `Directory.Build.props`: `<Version>1.0.0</Version>`. Both assemblies carry `1.0.0+<sha>`, and the
  About dialog reads `Version 1.0.0 (<sha>)`.
- `RELEASENOTES.md`: the `dotnet-release` first-release variant, dated 2026-12-21. It has a
  positioning paragraph, a *Feature overview* by theme covering everything on the roadmap,
  *Installing*, *Compatibility* and *Version*.
- `README.md`: written in full — the intro, the what's-new callout, *Features*, *Installing* (Linux,
  Windows, publishing only), *Building from source*, *File format* and *License*.
- `docs/RELEASE.md`: the runbook, adapted to an app. It covers pre-flight, merge `develop` → `main`,
  tag, push (once a remote exists), publish, install on Linux and Windows, post-release checks and
  the Windows installer's identity. It explains why there is no pack/push step.
- The About test reads `AppInfo.Version` instead of a literal, so a release no longer edits a test.

## Files/modules touched

- Modified: `Directory.Build.props`
- Modified: `README.md`, `RELEASENOTES.md`
- Created: `docs/RELEASE.md`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/Views/HelpDialogTests.cs`

## Runtime licence audit

The packages the published application redistributes, from `dotnet list package --include-transitive`
and the publish folder's contents. Licences were read from each package's `.nuspec` and, for the
`file` licences, from the file itself.

| Packages | Licence | Ships |
|---|---|---|
| Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Skia, .HarfBuzz, .X11, .FreeDesktop, .FreeDesktop.AtSpi, .Win32, .Native, .Remote.Protocol (12.1.4) | MIT | yes |
| SkiaSharp 3.119.4 (+ NativeAssets.Linux/Win32/macOS), HarfBuzzSharp 8.3.1.3 (+ NativeAssets) | MIT | yes |
| MicroCom.Runtime 0.11.6, Tmds.DBus.Protocol 0.94.1 | MIT | yes |
| Avalonia.Angle.Windows.Natives 2.1.27548.20260419 | BSD-3-Clause (ANGLE, its `LICENSE` file) | win-x64 only |
| CommunityToolkit.Mvvm 8.4.2, BouncyCastle.Cryptography 2.6.2 | MIT | yes |
| Microsoft.Extensions.* 10.0.16, System.Diagnostics.EventLog 10.0.16 | MIT | yes |
| NLog 6.1.4, NLog.Database 6.0.3 | BSD-3-Clause | yes |
| NLog.Extensions.Logging 6.1.4 | BSD-2-Clause | yes |
| Enigma.Avalonia.Desktop 1.3.0, Enigma.Configuration, Enigma.Core, Enigma.Icons, Enigma.Icons.Avalonia, Enigma.Icons.Phosphor, Enigma.Logging.Abstractions, Enigma.Logging.NLog (1.0.0) | MIT (`LICENSE.md`); Phosphor's artwork MIT, per the package's notices | yes |
| The .NET 10 runtime (self-contained Linux installs only) | MIT | when bundled |
| AvaloniaUI.DiagnosticsSupport 2.2.3 | — | no: Debug only (`IncludeAssets=None` outside Debug), absent from the publish |
| Avalonia.BuildServices 11.3.2 | MIT | no: build-time only |
| Microsoft.IO.RecyclableMemoryStream 3.0.1 | MIT | no assembly in the publish |

Every licence permits redistribution. The Inter typeface inside Avalonia.Fonts.Inter is under the SIL
Open Font License 1.1 upstream, which also permits embedding and redistribution; the package
declares only MIT, so this was not read from the package. The vendored Enigma.Msi worker (MIT /
MS-RL) only builds the MSI and is never inside it (`packaging/windows/Enigma.Msi.Worker/README.md`).

## Deviations & follow-ups

- `SECURITY.md` was not added, as planned: the repository has no remote. Add it from the
  `dotnet-release` template when the repository is published.
- The runbook's push step says "only once the repository has a remote": 1.0.0 is tagged locally.
- No dependency refresh (planned): the coupled Avalonia set stays at 12.1.4, the floor of
  Enigma.Avalonia.Desktop 1.3.0, and Hosting and NLog stay where they are.
- The MSI build is not run in this dev (no Windows here). It is step 6 of the runbook.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| README links | Relative links to `RELEASENOTES.md`, `docs/file-format.md`, `LICENSE.md` | The README is not packed into any package, so the nuget.org link rule does not apply; GitClient's README links the same way |
| Release-notes date | An italic *Released 2026-12-21.* line under the template's heading | The template has no date; the plan asked for one |
| What the notes say about runtimes | The Linux installer bundles .NET; the MSI and the publish scripts need it installed | That is what the scripts do: `publish.ps1` is framework-dependent, and the MSI packages its output |

## Build/test evidence

Baseline: see `docs/done/FEATURE-20A8.md` (0 warnings, 1015 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet build Enigma.Draw.slnx -c Release --no-incremental`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` and `… -c Release`: 1042 passed, 0 failed, both. The
  About test now expects `Version 1.0.0`, and `ProductVersionSourceTests` confirms `AppInfo.Version`
  equals `Directory.Build.props`.
- The runbook's `strings` command on the Release build prints
  `1.0.0+7c2c84159de9e3e236f1f45ffa7d35b0057540b4` for both `Enigma.Draw.Core.dll` and
  `Enigma.Draw.Desktop.dll`.
- The runbook's other commands were run earlier in this run: `publish.sh` and `install.sh` /
  `uninstall.sh` (FEATURE-BA25 PHASE01–02), the 116 MB / 37 MB publish sizes (PHASE02).
- Nothing ran `git tag`, `git push`, `dotnet pack` or `dotnet nuget push`.
- Doc sweep: `README.md` and `RELEASENOTES.md` are this dev's own work; `docs/file-format.md` is
  unaffected (the format stays version 1).
