# CODE-REVIEW-1F97 — [Medium] Window close failure goes unseen

## Summary

The questions about unsaved changes, asked when the window closes, now run as a command. If one fails, the
application's error handler logs and shows it at once, and the window can be closed again. Before, the window
stayed open without a word, and the error appeared only when the garbage collector found the task.

## Files/modules touched

- Modified: `src/Enigma.Draw.Desktop/Views/MainWindow.axaml.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Views/MainWindowCloseTests.cs`

## Deviations & follow-ups

- The command is private to the window, not in its view model as planned: what it ends with is the window's own
  `Close()`.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1082 passed (Core 727, Desktop 355).
- New: `AQuestionThatFails_IsReportedAtOnce_AndTheNextCloseAsksAgain`; before the change nothing was reported.
