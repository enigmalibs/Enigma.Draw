# CODE-REVIEW-7000 — [Medium] Export failures are not logged

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7000-log-export-failures`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A failed export leaves a trace in the log.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Desktop/Services/ExportService.cs:235`

**Why it matters** — opening and saving log their failures; exporting shows a message and discards the exception, so a report from a user cannot be explained.

**Corrected while building** — the finding also named the copies and the paste. `ClipboardService` logs those failures itself, so there was nothing to fix there.

**Evidence** — by reading.

**Recommended fix** — log a warning with the exception.

**Rule** — review-standards `reference/logging.md`.

## Steps

1. Inject `ILogger<T>` and log with the exception as first argument.
2. Tests that a failure is logged.

## Acceptance criteria

- Each handled export failure writes one warning with its exception.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Log levels elsewhere.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Level | Warning | The level `DocumentFiles` uses for the same kind of failure | Error |
