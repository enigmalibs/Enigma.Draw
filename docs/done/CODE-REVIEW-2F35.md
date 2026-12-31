# CODE-REVIEW-2F35 — [High] Save resets mode and symlinks

## Summary

Saving over an existing diagram changes its content only. On Unix the file keeps its permissions; before, a
private file became readable by everyone. A symbolic link stays a link and the file it leads to is written. A
read-only file is refused with the usual message about permissions, where it used to be replaced.

The writing itself moved to `AtomicFile` in Core, so that the exports can use it (CODE-REVIEW-6D00).

## Files/modules touched

- Created: `src/Enigma.Draw.Core/Files/AtomicFile.cs`, `tests/Enigma.Draw.Core.UnitTests/Files/AtomicFileTests.cs`
- Modified: `src/Enigma.Draw.Core/Serialization/DiagramFileStore.cs`

## Deviations & follow-ups

- Not kept, as planned: owner and group, extended attributes, hard links, Windows access-control lists.
- Not run on Windows. There the permissions step is skipped and the link step has no test.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A static class or an injected service | Static | It holds no state and wraps `File`, which the store calls directly already; the content comes from a callback, so a test can make a write fail |
| The temporary file's permissions | Private at first, then those of the file replaced | The content is never readable by more people than before |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- Whole suite: 1075 passed (Core 727, Desktop 348), none skipped on Linux. New: six cases in `AtomicFileTests`.
