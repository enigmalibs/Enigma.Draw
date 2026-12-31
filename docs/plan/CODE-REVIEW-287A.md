# CODE-REVIEW-287A — [High] Unknown enum value breaks drawing

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-287a-strict-enums`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A file whose enumeration value is not one of the documented names is refused as malformed, as the format document says.

## Finding

**Severity** — High

**Locations**

- `src/Enigma.Draw.Core/Serialization/DiagramSerializer.cs:114`

**Why it matters** — `JsonStringEnumConverter` accepts comma-separated lists and combines them. The result can be a value no code handles: drawing throws on every frame, or the diagram can no longer be saved.

**Evidence** — `"side": "bottom, left"` loads as 7, and rendering and bounds throw `ArgumentOutOfRangeException`; `"color": "gray, blue"` loads as 15, and saving throws `JsonException`.

**Recommended fix** — a converter that accepts exactly the documented names.

**Rule** — review-standards `reference/exceptions.md` *Crash on the user's input*; `reference/security.md`.

## Steps

1. `EnumNameConverter`: one name, in any letter case, and nothing else; writes the camelCase name.
2. Tests for lists, numbers in quotes, unknown names and every value's round trip.

## Acceptance criteria

- A list or a quoted number is refused with `DiagramFormatError.Malformed`.
- Every value of every enumeration round-trips; the samples load.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- The clipboard format, which uses the same options and gets the same rule.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Refuse, or replace with the default | Refuse | The document already says a wrongly spelled value makes the file malformed | A silent default, which would change the diagram |
