# CODE-REVIEW-8A99 — [High] Close drops edits during a save

## Summary

When a tab is closed and saved, and the diagram changes while the file is being written, the question about
unsaved changes comes back, because the change is not in the file. Before, the tab was closed and the change
lost.

## Files/modules touched

- Modified: `src/Enigma.Draw.Desktop/ViewModels/WorkspaceViewModel.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/WorkspaceViewModelTests.cs`,
  `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/FakeDiagramStore.cs`

## Deviations & follow-ups

- Added: removing a tab that another command has already closed does nothing. It would have thrown, for a tab
  closed twice during one slow save.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1069 passed (Core 721, Desktop 348).
- New: `AnEditMadeDuringTheSaveOfAClosingTab_IsAskedAbout`, for each second answer; all three fail without the
  change.
