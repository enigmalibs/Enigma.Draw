# CODE-REVIEW-3E87 — [Medium] Free connector ends unbounded

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3e87-free-end-limits`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A connector's free end is held to the same limits as a shape.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs:247`

**Why it matters** — a file may place a free end at 1e308. The bounds become NaN, Zoom to Fit leaves the view blank and the PNG export fails.

**Evidence** — reproduced for bounds, viewport and PNG.

**Recommended fix** — clamp it like a shape's position.

**Rule** — review-standards `reference/security.md`; `docs/file-format.md`.

## Steps

1. `NormalizeEnd` clamps `point` to ±1,000,000.
2. `docs/file-format.md`, rule 6.
3. Tests.

## Acceptance criteria

- A diagram with extreme free ends fits, draws and exports.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Values typed in the application (CODE-REVIEW-9098).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Clamp, or drop the connector | Clamp | Shapes are clamped | Dropping it, which loses content |
