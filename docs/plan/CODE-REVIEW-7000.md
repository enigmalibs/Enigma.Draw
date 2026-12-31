# CODE-REVIEW-7000 — [Medium] Export failures are not logged

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7000-log-export-failures`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A failed export or copy leaves a trace in the log.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Desktop/Services/ExportService.cs:134`
- `src/Enigma.Draw.Desktop/Services/ExportService.cs:213`
- `src/Enigma.Draw.Desktop/Services/ExportService.cs:235`
- src/Enigma.Draw.Desktop/ViewModels/EditCommandsViewModel.cs (`ToClipboardAsync`, `PasteAsync`)

**Why it matters** — opening and saving log their failures; exporting, copying and pasting show a message and discard the exception, so a report from a user cannot be explained.

**Evidence** — by reading.

**Recommended fix** — log a warning with the exception.

**Rule** — review-standards `reference/logging.md`.

## Steps

1. Inject `ILogger<T>` and log with the exception as first argument.
2. Tests that a failure is logged.

## Acceptance criteria

- Each handled export, copy and paste failure writes one warning with its exception.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Log levels elsewhere.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Level | Warning | The level `DocumentFiles` uses for the same kind of failure | Error |
