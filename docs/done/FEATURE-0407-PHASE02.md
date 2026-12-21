# FEATURE-0407-PHASE02 — Diagram model & JSON file format

## Summary

Added the Core geometry primitives (point, size, rectangle, affine matrix in Avalonia's row-vector
convention, angles, 2-decimal rounding), the immutable diagram model (shapes with a polymorphic
`"type"`, geometric shapes, connectors and their ends, the document), and the `.edraw` file format:
a serializer with an envelope check (format, version) before binding, a validator that drops or
clamps whatever an untrusted file gets wrong, and an atomic file store with a 32 MiB read cap. The
format is documented in `docs/file-format.md`, whose example a test loads verbatim.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Geometry/{Point2D,Size2D,Rect2D,Matrix2D,Angles,GeometryRounding}.cs`
- `src/Enigma.Draw.Core/Model/{ShapeColor,ShapeKind,Shape,GeometricShape,AnchorSide,ConnectorRouting,ConnectorKind,ConnectorEnd,Connector,DiagramDocument,IdGenerator}.cs`
- `src/Enigma.Draw.Core/Serialization/{DiagramFileType,DiagramFormatError,DiagramFormatException,DiagramSerializer,DiagramValidator,IDiagramStore,DiagramFileStore}.cs`
- `docs/file-format.md`
- `tests/Enigma.Draw.Core.UnitTests/TempDirectory.cs`, `Geometry/{Matrix2DTests,Rect2DTests}.cs`,
  `Serialization/{TestDocuments,DiagramSerializerTests,DiagramValidatorTests,DiagramFileStoreTests}.cs`

Modified: `tests/Enigma.Draw.Core.UnitTests/Enigma.Draw.Core.UnitTests.csproj` (copies
`docs/file-format.md` to the test output), `docs/roadmap.md`, `docs/plan/FEATURE-0407.md`.

## Deviations & follow-ups

- Added helpers beyond the plan's list where later phases need them: `Point2D` unary minus, `/`,
  `Normalized()`, `Zero`; `Rect2D.TopLeft`, `BottomRight`, `Size`, `Translate`; `Matrix2D.IsIdentity`,
  `TransformVector`, `CreateTranslation(Point2D)`; `GeometryRounding.Round(Point2D)`;
  `ConnectorEnd.Attached` / `Free` factories.
- `Shape` defaults to a 120×60 box (every property needs a default); the base properties carry
  `JsonPropertyOrder` so a file reads `type, id, x, y, width, height, rotation, color, pinned, …`.
- `DiagramSerializer.Deserialize(string, string formatName)` is internal: the clipboard envelope of
  `FEATURE-E5C5` reuses it with its own format name.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the envelope is checked | Parse a `JsonDocument` first, check `format` then `version`, then bind | A newer file is reported as *newer* even when its body would not bind; `{}` is *not a diagram* rather than an empty one | Binding first and checking the record's properties (a missing `format` would take its default) |
| C# `required` members during reading | Turned off by a resolver modifier | A file with a missing id loads and the validator drops that element, rather than refusing the whole file | Letting System.Text.Json refuse it |
| An end naming an unknown shape but holding a finite point | Kept as a free end | The point is a usable position; dropping the connector loses more | Dropping the connector |
| Text escaping | `UnsafeRelaxedJsonEscaping` | Non-ASCII text stays readable; the file is never embedded in HTML | The default encoder (`é` → `\u00E9`) |
| Quarter-turn rotations | Snap `cos`/`sin` below 1e-12 to 0 | A 90° rotation keeps whole-number corners | Accepting `6e-17` noise |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 109 passed, 0 failed (62 new in Core).
- The example in `docs/file-format.md` is loaded verbatim and round-trips unchanged
  (`DiagramSerializerTests.TheFileFormatExample_LoadsVerbatimAndRoundTrips`).
