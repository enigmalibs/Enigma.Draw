# FEATURE-41B6 — 1.0.0 docs for a public repository

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-41b6-public-release-docs`
**Run:** bugfix/2026-12-29-release-1-0-0

## Objective

The documents that ship with the 1.0.0 tag are true of the repository as it is now: public, on GitHub,
with 1.0.0 not yet tagged.

## Context & constraints

- FEATURE-6024 wrote the release documents when there was no remote. It deferred `SECURITY.md` to when
  "the repository is published", and its runbook says "1.0.0 was cut without" a remote.
- `origin` now exists and answers without credentials. `origin/develop` is the finished 1.0.0 work,
  `origin/main` is 54 commits behind it, and there is no tag.
- Enigma.GitClient has a `SECURITY.md`; the `dotnet-release` skill has its template.

## Steps

1. `SECURITY.md` from the template, for an application that opens files other people made.
2. `docs/RELEASE.md`: step 4 (*Push*) and the last post-release check without the "no remote" clauses;
   the supported-versions row of `SECURITY.md` in the pre-release checks.
3. `RELEASENOTES.md`: the 1.0.0 date becomes 2026-12-29.

## Acceptance criteria

- `SECURITY.md` exists, supports `1.0.x`, gives GitHub's private reporting route and no email address;
  every claim in its *Scope* is true of the code or of `docs/file-format.md`.
- `docs/RELEASE.md` no longer says the repository has no remote.
- `RELEASENOTES.md` has one 1.0.0 section, dated 2026-12-29.
- The build has no new warning and the whole suite passes.

## Out of scope

- `CONTRIBUTING.md`, CI, and GitHub settings (private vulnerability reporting is enabled by the owner).
- Tagging, pushing, and merging into `develop` or `main`: printed for the owner.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| `SECURITY.md` | Added now | The condition FEATURE-6024 set for it is met, and GitClient has one | Leaving it for 1.1 |
| Release date | 2026-12-29 | 1.0.0 was not tagged on 2026-12-21, and this run changes what it contains | Keeping a date on which nothing was released |
| Mentioning BUG-5645 in the notes | No | No published version ever had the defect | A *Fixes* section in a first release |
