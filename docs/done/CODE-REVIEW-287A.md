# CODE-REVIEW-287A — [High] Unknown enum value breaks drawing

## Summary

An enumeration value in a diagram file has to be exactly one of its names, in any letter case. The converter
used before also accepted a comma-separated list and a padded name, and combined the list into a value that may
not exist: drawing then failed on every frame, or the diagram could no longer be saved. Such a file is now
refused as malformed. What the application writes is unchanged.

## Files/modules touched

- Created: `src/Enigma.Draw.Core/Serialization/EnumNameConverter.cs`
- Modified: `src/Enigma.Draw.Core/Serialization/DiagramSerializer.cs`,
  `tests/Enigma.Draw.Core.UnitTests/Serialization/DiagramSerializerTests.cs`, `docs/file-format.md`

## Deviations & follow-ups

- The clipboard format uses the same options, and so the same rule.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Letter case | Any, as before | A hand-written `Gray` loaded until now |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1064 passed (Core 721, Desktop 343).
- New: refused values (5), any letter case (1), every value of the seven enumerations (7). Three of the refused
  values load with the old converter.
