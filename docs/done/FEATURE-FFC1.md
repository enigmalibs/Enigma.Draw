# FEATURE-FFC1 — Enigma.Avalonia.Desktop 1.4.0

## Summary

The application uses Enigma.Avalonia.Desktop 1.4.0. One of its changes needed an answer here: a dialog now
focuses its first button that can be pressed. In the icon picker that was *Cancel*, because *OK* stays
disabled until an icon is chosen, so Enter closed the picker. The picker now puts the focus in its search box.

## Files/modules touched

- Modified: `Directory.Packages.props`, `src/Enigma.Draw.Desktop/Views/IconPickerView.axaml.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/IconPickerDialogTests.cs`

## Deviations & follow-ups

- The other changes of 1.4.0 were checked against the code and need nothing: every dialog goes through
  `IContentDialogService` and none is opened from a button of another; the hosts and the storage provider are
  never null; no `DecimalEditor` is used; `Enigma.Core` and `BouncyCastle` were not referenced here.
- In the *Save changes?* question the focus is now on *Save*, so Enter saves.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the picker's focus goes | The search box | It is the first thing the user needs; the alternative, `FocusMainButton="False"` on the host, would change every dialog |

## Build/test evidence

**Run baseline** (on `feature/2026-12-31-release-1-1-0` after the planning commit, `abc0947`; cited by the
run's later done docs): `dotnet build Enigma.Draw.slnx --no-incremental` 0 warnings, 0 errors; both test
projects, 1043 passed (Core 708, Desktop 335), 0 failed. The strict rule applies to every dev.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- Whole suite: 1044 passed, 0 failed. New: `ThePicker_OpensWithTheFocusInTheSearchBox`, which failed on
  1.4.0 before the change with the focus on `PART_CloseButton`.
