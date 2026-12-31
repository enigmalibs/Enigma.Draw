# CODE-REVIEW-7EB2 — [High] Save As onto a file already open

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7eb2-save-as-open-file`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Two tabs never hold the same file.

## Finding

**Severity** — High

**Locations**

- `src/Enigma.Draw.Desktop/ViewModels/WorkspaceViewModel.cs:226`

**Why it matters** — Save As accepts the path of a file open in another tab. Both tabs then write to it, and the last save silently replaces the other's work.

**Evidence** — reproduced: after Save As, two tabs have the same `FilePath` and neither shows a change.

**Recommended fix** — refuse, and say which file is open.

**Rule** — review-standards severity scale (silent overwrite).

## Steps

1. `SaveAsAsync` looks the chosen path up in the open tabs; when another tab holds it, a message says so and nothing is written.
2. Tests: refused for another tab's file, allowed for the tab's own.

## Acceptance criteria

- Save As onto a file open in another tab writes nothing and explains why.
- Save As onto the tab's own file still saves.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Two running instances on one file.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Refuse, or close the other tab | Refuse | Closing a tab the user did not name could drop its changes | Closing or reloading the other tab |
