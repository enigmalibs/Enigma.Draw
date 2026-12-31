# CODE-REVIEW-E937 — [Medium] ExportService does too much

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-e937-split-export`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Exporting to a file and copying to the clipboard are separate, small services.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Desktop/Services/ExportService.cs:51`

**Why it matters** — eight constructor dependencies: one class draws, asks for a path, writes files, uses the clipboard, reads the settings and reports. Each change to one of them touches all.

**Evidence** — by reading.

**Recommended fix** — split by reason to change.

**Rule** — dotnet-di-design (5+ dependencies); review-standards `reference/solid.md` *Over-injection*.

## Steps

1. `ExportRenderer`: the SVG text or the PNG image of a session, from the settings and the theme.
2. `ExportService` keeps the files, `CopyService` takes the clipboard.
3. Registrations and tests follow.

## Acceptance criteria

- No export class has more than four dependencies.
- Behaviour is unchanged.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- `MainWindowViewModel`, whose parameters are its child view models, not services.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to split | Rendering, files, clipboard | Those are its three reasons to change | One class per format, which would repeat the reporting |
