# FEATURE-AEFA-PHASE01 — Classifier font model & layout

## Summary

UML classifiers get a `FontSize` (default 12, the member rows' size) and a `FontFamily` (`null` =
default font). `UmlClassifierLayout.Compute` scales every metric (name 13, keyword 11, members 12,
line heights, paddings, inset, minimum width) by `FontSize / 12`, and every row's style carries the
family, so the box grows with the font and files without the properties lay out exactly as before.
The inline editor edits a classifier's rows in their scaled size and family; the validator clamps the
size to 4–400 and trims the family on load; the file format documents both properties.

## Files/modules touched

- Modified: `src/Enigma.Draw.Core/Model/UmlClassifierShape.cs`
- Modified: `src/Enigma.Draw.Core/Uml/UmlClassifierLayout.cs`
- Modified: `src/Enigma.Draw.Core/Rendering/DiagramRenderer.cs`
- Modified: `src/Enigma.Draw.Core/Interaction/TextEditing.cs`
- Modified: `src/Enigma.Draw.Core/Serialization/DiagramValidator.cs`
- Modified: `docs/file-format.md`
- Created: `tests/Enigma.Draw.Core.UnitTests/Uml/UmlFontTests.cs`

## Deviations & follow-ups

- `UmlLayout` gained a `Scale` (default 1) with `PaddingX`, `LineHeight` and `CompartmentPaddingY`
  at that scale; the renderer and `TextEditing.UmlBounds` read them instead of the raw constants.
- New public helpers `UmlClassifierLayout.ScaleOf`, `NameStyle`, `StereotypeStyle`, `MemberStyle`
  replace the private `MemberRow`; a non-positive or non-finite size lays out at scale 1.
- `TextEditing.FontOf` now returns the name's style with `Bold` (and `Italic` when abstract); the
  inline editor only reads its size and family, so nothing visible changes there.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the scaled metrics live | On `UmlLayout` (`Scale` and three derived values) | Every caller already computes the layout; one source of truth |
| Font bounds constants | Reused `GeometricShape.MinFontSize` / `MaxFontSize` | One rule for every font field, as planned |

## Build/test evidence

Run baseline (taken on `feature/2026-12-21-uml-panels-connector-ends` before the first dev branch,
on `develop` @ 845503b plus the planning commit): `dotnet build Enigma.Draw.slnx --no-incremental`
0 warnings, 0 errors; `dotnet test --solution Enigma.Draw.slnx` 904 passed, 0 failed — clean, so the
strict rule applies to every dev of this run.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 925 passed, 0 failed (21 new in `UmlFontTests`: layout
  doubling at 24, scaled styles and family on every row, literals, minimum width, unusable sizes,
  `Normalize` growth, serializer round trip and defaults, validator clamping and trimming,
  `TextEditing.FontOf` and new-row bounds, renderer family and scaled inset).
- No fix cycle.
- Doc sweep: `docs/file-format.md` documents `fontSize` and `fontFamily` on *UmlClassifierShape*.
