# CODE-REVIEW-8A99 — [High] Close drops edits during a save

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-8a99-close-during-save`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Edits made while a closing tab is being saved are not lost.

## Finding

**Severity** — High

**Locations**

- `src/Enigma.Draw.Desktop/ViewModels/WorkspaceViewModel.cs:280`

**Why it matters** — Close, then Save, writes the document as it was when the write started, and removes the tab whatever changed meanwhile.

**Evidence** — reproduced with a store that waits: one shape written, two in the document, the tab closed.

**Recommended fix** — ask again while the tab still has unsaved changes.

**Rule** — dotnet-async *UI-thread marshaling*; review-standards severity scale.

## Steps

1. `TryCloseAsync` repeats the question while the tab is modified.
2. A test with a store that waits.

## Acceptance criteria

- A tab changed during its save is asked about again and stays open on Cancel.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Blocking the canvas during a save.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Ask again, or save again silently | Ask again | The edit may be one the user does not want | A silent second save, which could repeat for ever |
