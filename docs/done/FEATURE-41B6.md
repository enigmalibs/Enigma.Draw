# FEATURE-41B6 — 1.0.0 docs for a public repository

## Summary

The release documents now match the repository as it is: on GitHub, readable by anyone, and with 1.0.0
not yet tagged.

- `SECURITY.md`: from the `dotnet-release` template, supporting `1.0.x`, with GitHub's private reporting
  route. Its scope is what the application takes from outside (`.edraw` files, the clipboard), what it
  writes, and the installers.
- `docs/RELEASE.md`: the *Push* step is unconditional, the last check looks for the tag on `origin`, and
  the pre-release checks include the supported version in `SECURITY.md`.
- `RELEASENOTES.md`: 1.0.0 is dated 2026-12-29.

## Files/modules touched

- Created: `SECURITY.md`
- Modified: `docs/RELEASE.md`, `RELEASENOTES.md`

## Deviations & follow-ups

- None from the plan.
- **For the owner:** `SECURITY.md` sends reporters to *Report a vulnerability*, which GitHub shows only
  once *Private vulnerability reporting* is enabled in the repository's security settings. Whether it is
  enabled was not checked.
- If 1.0.0 is tagged on another day, its date is the third line of `RELEASENOTES.md`.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Link from `SECURITY.md` to `docs/file-format.md` | A relative link | The file is not packed into a package; the README links the same way |
| Saying that the application makes no network connection | Left out | `src/` has no network code, but its libraries were not audited for it |

## Build/test evidence

Baseline: see `docs/done/BUG-5645.md` (0 warnings, 1042 passing — strict rule).

- `dotnet build Enigma.Draw.slnx --no-incremental`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1043 passed, 0 failed, green on the first run (no code
  changed).
- `SECURITY.md` holds no email address. Its claims were checked against `docs/file-format.md` (*What a
  reader does with an untrusted file*), `DiagramFileType`, `DiagramClipboard` and `ExportService`.
- `docs/RELEASE.md` has no "no remote" clause left; `RELEASENOTES.md` has one 1.0.0 section.
- `git -c credential.helper= ls-remote origin HEAD` answers: the repository is readable without
  credentials.
- Doc sweep: the README needs no change.
