# FEATURE-D5F7 — Release 1.1.0

## Summary

Version 1.1.0 is ready to merge and tag. The version, the release notes, the README's what's-new callout and the
supported version are updated. The sizes given for a Linux installation were corrected: 114 MB with the runtime
and 34 MB without, now that Enigma.Core and BouncyCastle are gone.

## Files/modules touched

- Modified: `Directory.Build.props`, `RELEASENOTES.md`, `README.md`, `SECURITY.md`, `docs/RELEASE.md`,
  `packaging/linux/install.sh` (its help text)

## Deviations & follow-ups

- Not checked: the application on a real screen, the MSI, and anything on Windows. `docs/RELEASE.md` step 7 lists
  what to look at after installing.
- Nothing is tagged, pushed or published: steps 2 to 7 of `docs/RELEASE.md` are the maintainer's.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx -c Release`: 0 warnings, 0 errors. Both suites in Release: 1130 passed (Core 744,
  Desktop 386), 0 failed, 0 skipped. The Debug build and suites: the same.
- The Release build of `Enigma.Draw.Core.dll` carries `1.1.0+<commit>`.
- `dotnet list package --outdated` and `--vulnerable`: nothing.
- `packaging/linux/install.sh` was run into scratch folders, with the runtime and without: both entries pass
  `desktop-file-validate`. Started without a display, both installed applications left a `startup-error.log`
  that names version 1.1.0.
