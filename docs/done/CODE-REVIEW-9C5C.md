# CODE-REVIEW-9C5C — [Low] Start-up failure leaves no trace

## Summary

When the application fails to start, the failure is written to `logs/startup-error.log`, beside the log, before
the process ends: when, which version, on which system, and the exception. The next failure replaces it.

Trying it with the real application showed a second fault, fixed here too: without a `~/.config` folder, as on a
new account, no path could be built and the application could not start. The folder is now created.

## Files/modules touched

- Created: `src/Enigma.Draw.Desktop/Services/StartupErrorLog.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Services/StartupErrorLogTests.cs`
- Modified: `src/Enigma.Draw.Desktop/Program.cs`, `src/Enigma.Draw.Core/Settings/AppPaths.cs`

## Deviations & follow-ups

- Creating the folder of the user's settings is not in the plan.
- A failure of native code that ends the process without an exception still leaves nothing.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When the file cannot be located or written | Nothing is said | The failure itself must reach the system unchanged |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1113 passed (Core 744, Desktop 369).
- New: four tests of the writer.
- The built application was started without a display. With no configuration folder: the folder is created and
  the file holds `XOpenDisplay failed`. With a folder that may not be created: the same exception ends the
  process, nothing hides it.
