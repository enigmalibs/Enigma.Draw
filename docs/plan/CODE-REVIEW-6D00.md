# CODE-REVIEW-6D00 — [Medium] Failed export truncates the file

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-6d00-atomic-export`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A failed export leaves the file that was there before.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Desktop/Services/ExportService.cs:104`
- `src/Enigma.Draw.Desktop/Services/ExportService.cs:172`

**Why it matters** — both exports write straight into the destination. A full disk or a lost network drive leaves a cut-off image in place of the previous one.

**Evidence** — by reading.

**Recommended fix** — write through `AtomicFile`, as a diagram is saved.

**Rule** — review-standards `reference/exceptions.md` *Catch blocks* (write path).

## Steps

1. Export through `AtomicFile` (CODE-REVIEW-2F35).
2. A test that a failing write keeps the previous file and leaves no temporary one.

## Acceptance criteria

- After a failed export the previous file is intact.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Export formats.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which mechanism | `AtomicFile` | One way to write a file in the application | A second temporary-file routine |
