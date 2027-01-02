# FEATURE-3B56 — Release 1.2.0

**Status:** TODO
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

Version 1.2.0 is ready to merge and tag: version, release notes, README callout and supported version.

## Context & constraints

- An application, not a package: no pack and no push to NuGet.
- `<Version>` is in `Directory.Build.props`; the tags are `1.0.0` and `1.1.0`, without a prefix.

## Steps

1. `<Version>` 1.1.0 → 1.2.0.
2. `RELEASENOTES.md`: a dated 1.2.0 section with features, every dependency change and compatibility.
3. README callout, `SECURITY.md` supported version, any document the run made wrong.
4. Other packages: the updates that are out, except version-coupled sets.
5. Build and test in Release.

## Acceptance criteria

- `docs/RELEASE.md` step 1 passes.
- Nothing is tagged, pushed or published.

## Out of scope

- Building the MSI, which needs Windows.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | 1.2.0 | The specification asks for x.y+1.z | 2.0.0: nothing is taken away |
