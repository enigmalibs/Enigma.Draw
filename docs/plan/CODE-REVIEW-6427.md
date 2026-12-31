# CODE-REVIEW-6427 — [Low] Carriage return in loaded labels

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-6427-label-line-ends`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Text from a file uses one line ending.

## Finding

**Severity** — Low

**Locations**

- `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs:305`
- `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs:323`
- `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`

**Why it matters** — a file written elsewhere may hold `\r\n`. Connector labels are split on `\n` only, so the `\r` is measured, drawn and exported.

**Evidence** — reproduced in the SVG export.

**Recommended fix** — normalise line endings when a file is read.

**Rule** — `docs/file-format.md` (`\n` breaks a line).

## Steps

1. The validator turns `\r\n` and `\r` into `\n` in shape texts and labels.
2. `docs/file-format.md`.
3. Tests.

## Acceptance criteria

- No text of a loaded diagram holds a carriage return.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Text typed in the application, which is already normalised.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where | The validator | One place, for files and the clipboard | Each renderer |
