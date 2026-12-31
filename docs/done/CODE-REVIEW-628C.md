# CODE-REVIEW-628C — [Low] Error handling services untested

## Summary

The five classes that act when something went wrong have tests of their own.

| Class | Lines covered before | After |
|---|---|---|
| `ErrorReporter` | 17 % | 100 % |
| `ClipboardService` | 9 % | 100 % |
| `SettingsWriter` | 55 % | 100 % |
| `UnsavedChangesPrompt` | 63 % | 100 % |
| `TaskExtensions` | 0 % | 100 % |

The info bar, the dialog and the settings file are the real ones, in the headless window or a temporary folder.
Only the clipboard that refuses is a stand-in.

## Files/modules touched

- Created, under `tests/Enigma.Draw.Desktop.UnitTests/`: `Extensions/TaskExtensionsTests.cs`,
  `Services/{ErrorReporter,ClipboardService,SettingsWriter,UnsavedChangesPrompt}Tests.cs`,
  `Infrastructure/{FakeErrorReporter,RefusingClipboard}.cs`

## Deviations & follow-ups

- No fault was found in the five classes, and none of them changed.
- The system's own clipboard is not exercised, only the headless one.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The clipboard that refuses | A `DispatchProxy` | Avalonia lets no one else implement `IClipboard` |
| Waits in the settings tests | Ended after ten seconds | A lock never released should fail a test, not hang the run |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1130 passed (Core 744, Desktop 386).
- New: 17 tests. They pass on the code as it was, so each class was broken on purpose to check them: the bar
  shown from the wrong thread, a clipboard failure swallowed, the settings failure told each time, the lock never
  released, "Don't save" taken for "Save", only the first of several failures reported. A test failed each time.
