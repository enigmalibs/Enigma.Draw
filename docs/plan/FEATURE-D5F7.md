# FEATURE-D5F7 — Release 1.1.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-d5f7-release-1-1-0`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

Version 1.1.0 is ready to tag: version, release notes, README callout, supported version and runbook.

## Context & constraints

- An application, not a package: no pack and no push to NuGet.
- `<Version>` is in `Directory.Build.props`; the only tag is `1.0.0`, without a prefix.

## Steps

1. `<Version>` 1.0.0 → 1.1.0.
2. `RELEASENOTES.md`: a dated 1.1.0 section with fixes, every dependency change and compatibility.
3. README callout, `SECURITY.md` supported version, any document a fix made wrong.
4. Build and test in Release; print the runbook.

## Acceptance criteria

- `docs/RELEASE.md` step 1 passes.
- Nothing is tagged, pushed or published.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Building the MSI, which needs Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | 1.1.0 | The specification asks for x.y+1.z with z unchanged | 1.0.1 |
