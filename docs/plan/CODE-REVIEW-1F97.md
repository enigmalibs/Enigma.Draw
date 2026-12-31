# CODE-REVIEW-1F97 — [Medium] Window close failure goes unseen

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1f97-observe-close`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A failure while the window closes is reported at once.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Desktop/Views/MainWindow.axaml.cs:39`

**Why it matters** — the closing questions run in a discarded task. If one fails, the window just stays open; the error appears only when the garbage collector finds the task.

**Evidence** — by reading.

**Recommended fix** — run it as a command, whose failures reach the error reporter.

**Rule** — dotnet-async; review-standards `reference/exceptions.md` *Exceptions lost*.

## Steps

1. The closing sequence becomes an `AsyncRelayCommand` of the window's view model.
2. A test that a failure reaches the dispatcher's handler.

## Acceptance criteria

- A failing close is reported immediately, and the window can be closed again.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- The questions themselves.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How to observe it | An `AsyncRelayCommand` | Its exceptions already reach the installed handler | `async void`; a reporter in the window |
