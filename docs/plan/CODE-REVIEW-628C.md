# CODE-REVIEW-628C — [Low] Error handling services untested

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-628c-error-path-tests`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

The services that report failures are tested.

## Finding

**Severity** — Low

**Locations**

- `src/Enigma.Draw.Desktop/Services/ErrorReporter.cs`
- `src/Enigma.Draw.Desktop/Services/ClipboardService.cs`
- `src/Enigma.Draw.Desktop/Services/SettingsWriter.cs`
- `src/Enigma.Draw.Desktop/Services/UnsavedChangesPrompt.cs`
- `src/Enigma.Draw.Desktop/Extensions/TaskExtensions.cs`

**Why it matters** — these run when something already went wrong, and nothing would show that they broke.

**Evidence** — coverage: 17 %, 9 %, 55 %, 63 % and 0 %, against 92.8 % overall.

**Recommended fix** — tests for each.

**Rule** — review-standards `reference/tests.md`; xunit-v3.

## Steps

1. Tests for each service, with the headless window where one is needed.

## Acceptance criteria

- Each of the five is covered above 80 %, or the record says what cannot be reached headless.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- `FilePrompts`, a thin layer over the platform's pickers.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Scope | The five that handle failures | That is where a silent break costs most | A coverage target for the solution |
