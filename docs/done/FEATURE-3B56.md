# FEATURE-3B56 — Release 1.2.0

**Item:** FEATURE-3B56 — Release 1.2.0
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Version 1.2.0 is ready to merge and tag: the version, dated release notes, the README's callout and the supported version. Nothing is tagged, pushed or published.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`, `SECURITY.md`, `docs/roadmap.md`, `docs/plan/FEATURE-3B56.md`
- Created: `docs/done/FEATURE-3B56.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Other packages | None changed | `dotnet list package --outdated` has no update for any project, and `--vulnerable` finds nothing |

## Deviations & follow-ups

- To do by the maintainer, from `docs/RELEASE.md`: merge into `develop` then `main`, tag `1.2.0`, push, install, and build the MSI on Windows.
- The window was only run headless. Its rounded corners on a Linux desktop, and the window on Windows, are to be looked at before the tag.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`: the callout. `docs/RELEASE.md` and `install.sh`: the sizes they give, 114 MB and 34 MB, were measured again and are still right.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- Release configuration: 0 warnings, 0 errors; `dotnet test --solution Enigma.Draw.slnx -c Release`: 1205 tests, all passed.
- `Enigma.Draw.Core.dll` holds `1.2.0+<sha>`, and the About dialog says 1.2.0.
