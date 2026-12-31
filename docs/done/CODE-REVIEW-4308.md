# CODE-REVIEW-4308 — [Medium] SVG export can be malformed

## Summary

The SVG export leaves out the characters that XML 1.0 does not allow, such as the vertical tab that text pasted
from an office application can hold. One of them made browsers refuse the whole file. The diagram itself keeps
its text.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Export/SvgDrawingSurface.cs`
- Modified, in `tests/Enigma.Draw.Core.UnitTests/Export/`: `SvgDrawingSurfaceTests.cs`, `SvgExporterTests.cs`

## Deviations & follow-ups

None.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Half a surrogate pair | Left out too | It is not a character, and the clipboard gets the text without the replacement a file write makes |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1087 passed (Core 732, Desktop 355).
- New: four cases for the escaping, and an export with a control character in a shape, a classifier, a font name
  and a label, which is parsed as XML.
