# CODE-REVIEW-7EB2 — [High] Save As onto a file already open

## Summary

Save As onto a file that another tab has open is refused with a message, and nothing is written. Before, both
tabs then had the same file, and each save silently replaced the other tab's work. Save As onto the tab's own
file still saves.

## Files/modules touched

- Modified, in `src/Enigma.Draw.Desktop/`: `ViewModels/WorkspaceViewModel.cs`, `Services/IDocumentFiles.cs`,
  `Services/DocumentFiles.cs`
- Modified: `tests/Enigma.Draw.Desktop.UnitTests/ViewModels/WorkspaceViewModelTests.cs`

## Deviations & follow-ups

- Files are compared by path, as when opening one: the same file reached through a symbolic link counts as
  another file.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Who shows the message | `IDocumentFiles` | It already words every other save failure, and the workspace needs no new dependency |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1066 passed (Core 721, Desktop 345).
- New: `SaveAs_OntoAFileOpenInAnotherTab_IsRefused`, `SaveAs_OntoTheTabsOwnFile_Saves`.
