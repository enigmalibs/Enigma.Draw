# CODE-REVIEW-9C5C — [Low] Start-up failure leaves no trace

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-9c5c-startup-failure`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A failure before the log exists can still be found.

## Finding

**Severity** — Low

**Locations**

- `src/Enigma.Draw.Desktop/Program.cs:20`
- `src/Enigma.Draw.Desktop/App.axaml.cs:68`

**Why it matters** — the last-resort handlers are installed at the end of the start. An earlier failure ends the process; started from a launcher, nothing is shown or written.

**Evidence** — by reading.

**Recommended fix** — write the failure to a file beside the log, then let the process end.

**Rule** — review-standards `reference/exceptions.md` *Global handlers*.

## Steps

1. `Program.Main` writes an unhandled start-up exception to `logs/startup-error.log` and rethrows.
2. Tests of the writer.

## Acceptance criteria

- A failing start leaves its exception in the log folder.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- A window for the failure.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where to write | A file of its own in the log folder | The logger may be what failed | The application log |
