# CODE-REVIEW-4308 — [Medium] SVG export can be malformed

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-4308-svg-characters`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

An exported SVG is always well-formed XML.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Core/Export/SvgDrawingSurface.cs:127`

**Why it matters** — text pasted from an office application can hold a vertical tab or another character XML 1.0 forbids. It is written as it is, and browsers refuse the file.

**Evidence** — reproduced: a shape with U+000B in its text exports an SVG that `XmlReader` rejects.

**Recommended fix** — leave out the characters XML forbids.

**Rule** — review-standards `reference/security.md` *Injection*.

## Steps

1. `Escape` drops what `XmlConvert.IsXmlChar` refuses and keeps surrogate pairs.
2. Tests that parse the exported file.

## Acceptance criteria

- An SVG with control characters in any text parses.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Changing the text in the document.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Drop, or replace with U+FFFD | Drop | The canvas shows nothing for them either | A visible replacement character |
