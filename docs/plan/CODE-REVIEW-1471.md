# CODE-REVIEW-1471 — [Medium] Quadratic shape lookups

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1471-shape-index`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Large diagrams stay fluid: finding a shape by its id does not scan the document.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Core/Connectors/ConnectorGeometry.cs:190`
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs:787`
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs:892`
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs:923`

**Why it matters** — each connector end scans every shape, on each draw, hit test and bounds computation; three editor operations scan again for each shape they change.

**Evidence** — measured with as many connectors as shapes: a pointer move costs 27 ms at 2,000 shapes and 183 ms at 5,000; restyling 8,000 shapes takes 0.3 s.

**Recommended fix** — an index of the shapes by id, built once per shape list, and one pass per edit.

**Rule** — review-standards `reference/performance.md` *Quadratic lookups*.

## Steps

1. `ShapeIndex`: the shapes of a list by id, kept as long as the list is.
2. `ConnectorGeometry` uses it; the three editor operations replace shapes in one pass.
3. Measure again; tests on correctness, not on time.

## Acceptance criteria

- The hit test at 5,000 shapes is at least five times faster.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- A spatial index.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where to keep the index | A `ConditionalWeakTable` keyed by the shape list | The document is an immutable record: a field would be copied by `with` and compared by `Equals` | A field in `DiagramDocument` |
