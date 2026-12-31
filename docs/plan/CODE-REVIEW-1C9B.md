# CODE-REVIEW-1C9B — [Medium] PNG encoding blocks the window

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-1c9b-png-off-ui`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

The window stays responsive while a PNG is compressed and written.

## Finding

**Severity** — Medium

**Locations**

- `src/Enigma.Draw.Desktop/Services/ExportService.cs:172`

**Why it matters** — compressing and writing run on the UI thread, about 0.4 s for 21 megapixels and more than 1 s near the 64-megapixel limit, longer on a slow drive.

**Evidence** — measured headless in a Debug build: 390 ms at 21 megapixels, 1.6 s at 86; the figure at the limit is interpolated.

**Recommended fix** — encode and write on the thread pool; only the drawing needs the UI thread.

**Rule** — dotnet-async; review-standards `reference/performance.md` *I/O on the UI thread*.

## Steps

1. Encode and write in `Task.Run`, through `AtomicFile`.
2. A test that the encoding does not run on the UI thread.

## Acceptance criteria

- Encoding and writing happen off the UI thread; the file is the same.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- The clipboard's own encoding, which the platform does.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What moves | Encoding and writing | Avalonia draws on the UI thread | A separate render thread |
