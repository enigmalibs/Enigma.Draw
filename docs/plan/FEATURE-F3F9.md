# FEATURE-F3F9 — Latest version of the other packages

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-f3f9-other-packages`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Every other package is at its latest stable version on nuget.org.

## Context & constraints

- Avalonia, .Desktop, .Themes.Fluent, .Fonts.Inter, .Headless, .Skia: 12.1.4 → 12.2.2, one coupled set.
- Enigma.Icons.Avalonia and Enigma.Icons.Phosphor: 1.0.0 → 1.1.1, together.
- Microsoft.Extensions.Hosting: 10.0.16 → 11.0.1, which has a `net10.0` target.
- Already latest: Enigma.Configuration, Enigma.Logging.NLog, AvaloniaUI.DiagnosticsSupport, xunit.v3, Microsoft.Testing.Extensions.CodeCoverage.

## Steps

1. `Directory.Packages.props`: the versions above, and the comments that state the old rules.
2. `dotnet list package --outdated` lists nothing; `--vulnerable` and `--deprecated` list nothing.
3. Whole suite; a `linux-x64` publish still leaves out native symbols.

## Acceptance criteria

- Every direct package is at its latest stable version.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Pre-release versions.
- A move to `net11.0`: the applications stay on the .NET 10 LTS.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Hosting: 10.0.x band or latest | 11.0.1 | The specification asks for the latest version, and the package supports `net10.0` | The newest 10.0.x, which the old comment asked for |
