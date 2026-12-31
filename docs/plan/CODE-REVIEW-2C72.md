# CODE-REVIEW-2C72 — [Low] Very wide diagram fails as PNG

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-2c72-png-minimum-scale`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

A diagram of any allowed size exports as PNG.

## Finding

**Severity** — Low

**Locations**

- `src/Enigma.Draw.Core/Export/PngSizing.cs:37`

**Why it matters** — the scale is rounded down to the hundredth. Beyond 1.6 million units it becomes 0, and creating a 0 × 0 image throws.

**Evidence** — reproduced: 1,900,000 units give scale 0.

**Recommended fix** — below a hundredth, keep the exact scale; never less than one pixel.

**Rule** — review-standards `reference/exceptions.md` *Crash on the user's input*.

## Steps

1. `Fit` keeps an exact scale under 0.01; `PixelSize` is at least 1 × 1.
2. The status message shows such a scale.
3. Tests.

## Acceptance criteria

- The largest allowed diagram gives an image within the limits.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Tiled export.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Smallest scale | No lower bound | The limits on the image already bound it | Refusing the export |
