# CODE-REVIEW-6427 — [Low] Carriage return in loaded labels

## Summary

A diagram written with Windows line ends no longer carries carriage returns into its labels, where they were
measured, drawn and exported. When a file is opened or a fragment is pasted, `\r\n` and a lone `\r` become `\n`
in every text: shapes, the three labels of a connector, and the name and rows of a classifier.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`, `docs/file-format.md` (rule 7),
  `tests/Enigma.Draw.Core.UnitTests/Serialization/DiagramValidatorTests.cs`

## Deviations & follow-ups

- The texts of classifiers are included: the plan's step named shape texts and labels, its acceptance criterion
  every text.

## Decisions taken at build time

None beyond the plan.

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors. Whole suite: 1100 passed (Core 744, Desktop 356).
- New: one test over all eight kinds of text, which failed without the fix. It also checks that a document
  already normalised comes back as the same instance.
