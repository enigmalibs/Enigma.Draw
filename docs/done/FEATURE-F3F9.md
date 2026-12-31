# FEATURE-F3F9 — Latest version of the other packages

## Summary

Every package that had a newer stable version now uses it:

| Package | From | To |
|---|---|---|
| Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Headless, .Skia | 12.1.4 | 12.2.2 |
| Enigma.Icons.Avalonia, Enigma.Icons.Phosphor | 1.0.0 | 1.1.1 |
| Microsoft.Extensions.Hosting | 10.0.16 | 11.0.1 |

The comments that stated the previous rules were corrected with them.

## Files/modules touched

- Modified: `Directory.Packages.props`, `src/Enigma.Draw.Desktop/Enigma.Draw.Desktop.csproj` (a comment)

## Deviations & follow-ups

- `Avalonia.Headless.XUnit` stays out: its 12.2.2 build still requires `xunit.v3.extensibility.core` below 4.0.
- Hosting 11 runs on .NET 10. The applications stay on the .NET 10 LTS.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Avalonia at 12.2.2 although Enigma.Avalonia.Desktop is built on 12.1.4 | 12.2.2 | The specification asks for the latest; the library's notes state that its own suite passes on 12.2.2 |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1044 passed, 0 failed.
- `dotnet list Enigma.Draw.slnx package` with `--outdated`, `--vulnerable` and `--deprecated`: nothing listed.
- Release publish with ReadyToRun, exit 0 for `win-x64` (82 files, 59 MB) and `linux-x64` (80 files, 53 MB).
  The only symbol files are the application's own two; `BouncyCastle` is gone from both.
- Not checked: the application was not started from these publishes.
