# CODE-REVIEW-290E — [Low] Raw exception messages shown

## Summary

No message shows the text of an exception any more. `FailureText` words every failure of a file, for opening,
saving, exporting and the settings. It now also recognises a full disk or an exceeded quota, a file used by
another application, a missing folder and a name that is too long. Anything else says that the file could not be
read or written, and where the log is. The bar for an unexpected error says that work can go on and be saved, and
where the log is.

## Files/modules touched

- Created: `src/Enigma.Draw.Desktop/Services/FailureText.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/FailureTextTests.cs`
- Modified: `src/Enigma.Draw.Desktop/Services/{FileFailures,ErrorReporter,SettingsWriter}.cs`,
  `src/Enigma.Draw.Desktop/App.axaml.cs`, and the tests that build a `FileFailures`

## Deviations & follow-ups

- `SettingsWriter` showed an exception's message too; the finding had missed it.
- The codes of Windows and macOS are tested as numbers only, not against those systems.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the services know the log's path | `FailureText` is registered with the path the log is given | One path, also right in the tests |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1109 passed (Core 744, Desktop 365).
- New: nine tests of `FailureText`. On Linux, two of them meet the real thing: a write to `/dev/full`, and a
  file held open by another stream.
- `DocumentFilesTests` expected the raw message of an `IOException`; it now expects the path of the log.
