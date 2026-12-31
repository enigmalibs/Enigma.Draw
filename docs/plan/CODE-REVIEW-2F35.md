# CODE-REVIEW-2F35 — [High] Save resets mode and symlinks

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2f35-save-file-identity`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Saving a diagram changes its content and nothing else about the file.

## Finding

**Severity** — High

**Locations**

- `src/Enigma.Draw.Core/Serialization/DiagramFileStore.cs:61`
- `src/Enigma.Draw.Core/Serialization/DiagramFileStore.cs:72`

**Why it matters** — the save writes a new file and moves it over the old one. A private file becomes readable by everyone, a symbolic link becomes a separate file while its target keeps the old content, and a read-only file is overwritten.

**Evidence** — reproduced: mode 0600 becomes 0644; the link is gone and its target is unchanged; a 0400 file is replaced.

**Recommended fix** — write beside the link's target, with the original's mode, after checking that the original may be written.

**Rule** — review-standards `reference/security.md`.

## Steps

1. `AtomicFile` in Core: resolves links, checks write access, writes a temporary file with the original's mode, flushes and moves it.
2. `DiagramFileStore` uses it.
3. Tests on Unix for the three cases; the existing ones still hold.

## Acceptance criteria

- The mode of an existing file is kept, a link stays a link and its target gets the content, a read-only file is refused and unchanged.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Windows access-control lists, which this machine cannot test.
- Extended attributes and ownership.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Read-only file | Refuse with the usual permission message | The user protected it; Save As remains | Overwriting it as today |
