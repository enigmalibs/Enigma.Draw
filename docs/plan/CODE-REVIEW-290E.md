# CODE-REVIEW-290E — [Low] Raw exception messages shown

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-290e-user-messages`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Messages say what happened in the user's terms; the technical detail goes to the log.

## Finding

**Severity** — Low

**Locations**

- `src/Enigma.Draw.Desktop/Services/ErrorReporter.cs:55`
- `src/Enigma.Draw.Desktop/Services/DocumentFiles.cs:90`
- `src/Enigma.Draw.Desktop/Services/ExportService.cs:236`

**Why it matters** — the text of an exception is written for developers, and often names internal types or parameters.

**Evidence** — by reading.

**Recommended fix** — one place that words a failure, and a pointer to the log for the unexpected.

**Rule** — review-standards `reference/exceptions.md` *Raw `ex.Message` shown*.

## Steps

1. `FailureText` words file failures, a full disk included; used by opening, saving and exporting.
2. The unexpected-error bar says where the log is.

## Acceptance criteria

- No service shows `Exception.Message`.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Translation.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Unexpected errors | A fixed sentence and the log's path | The user can send the log | Hiding that something failed |
