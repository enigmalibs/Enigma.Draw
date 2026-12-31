# CODE-REVIEW-9098 — [Low] Out-of-range values not kept

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-9098-edit-limits`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

The editor applies the limits the file format has.

## Finding

**Severity** — Low

**Locations**

- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs:796`

**Why it matters** — X = 5,000,000 is accepted, saved, and read back as 1,000,000: the diagram changes without a word.

**Evidence** — reproduced for position and size.

**Recommended fix** — clamp in the editor.

**Rule** — `docs/file-format.md` rule 3.

## Steps

1. `Checked` clamps size and position to the validator's limits.
2. Tests.

## Acceptance criteria

- What is saved is what is read back.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Moving a whole selection past the limit.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Clamp or refuse | Clamp | The font size and the corner radius are clamped | Refusing, which leaves the field without an explanation |
