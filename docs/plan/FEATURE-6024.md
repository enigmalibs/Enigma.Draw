# FEATURE-6024 — Release 1.0.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-6024-release-1-0-0`
**Run:** feature/2026-12-21-icons-packaging-release

## Objective

Cut version **1.0.0** of Enigma Draw: the version set once for the solution, a dated release-notes
file describing the whole application, a README worth landing on, a release runbook in
`docs/RELEASE.md`, the runtime licence audit, and the merge/tag commands printed for the user.

## Context & constraints

- **An app, not a package.** No project has a `PackageId`; per `dotnet-release`'s *App vs library*
  the version, the release notes, the README callout and the tag apply; `dotnet pack` /
  `dotnet nuget push`, the twelve package properties and the guides do not.
- After FEATURE-BA25 PHASE04 the version lives in `Directory.Build.props` (`0.1.0`);
  `AppInfo.Version` reads the informational version. `HelpDialogTests.About_ShowsTheNameVersionAndCopyright`
  expects `Version 0.1.0`.
- `RELEASENOTES.md` is an empty placeholder and `README.md` holds only its title: both are filled
  from the `dotnet-release` templates (an empty file counts as missing), adapted to an app.
- The repository has **no remote** and **no tags**; work is integrated on `develop`, the default
  branch is `main`.
- What shipped, from `docs/roadmap.md` and `docs/done/`: tabs and `.edraw` files, the canvas (zoom,
  pan, grid, selection, undo, resize/rotate handles), shapes and styling, align/distribute/z-order,
  icon shapes, clipboard and context menus, connectors (kinds, labels, connection points along
  sides), UML class diagrams, PNG/SVG export and copy, shortcuts reference and About dialog, creation
  modes, multi-shape inspector, fonts, resizable panels; and this run's icon and packaging.
- A run never tags, pushes or merges into `develop`/`main`: those commands are printed.

## Steps

1. `Directory.Build.props`: `<Version>1.0.0</Version>`.
2. `HelpDialogTests`: the About line expects `Version {AppInfo.Version}` rather than a literal, so a
   release no longer edits a test.
3. `RELEASENOTES.md` — the first-release variant: `# Enigma Draw v1.0.0 Release Notes`, dated
   2026-12-21, a positioning paragraph, *Feature overview* by theme, *Installing*, *Compatibility*
   (Linux and Windows x64, .NET 10, Avalonia 12.1.4) and *Version*.
4. `README.md` — the template's order adapted to an app: intro, what's-new callout, *Features*,
   *Installing* (Linux installer, Windows MSI, publish scripts), *Building from source*, *File format*
   (pointing at `docs/file-format.md`), *License*.
5. `docs/RELEASE.md` — from the `dotnet-release` template, adapted to an app: pre-flight, merge into
   `develop` then `main`, tag, (push when a remote exists), publish, install on Linux and Windows,
   post-release checks, the Windows installer's identity; the pack and push steps dropped, and why.
6. The runtime licence audit, in the completion doc: every package the published application
   redistributes, with its licence, read from the restored packages.
7. Print the runbook.

## Acceptance criteria

- `dotnet build Enigma.Draw.slnx -c Release` has zero warnings and `dotnet test --solution
  Enigma.Draw.slnx -c Release` is green.
- The built assemblies carry `1.0.0`; the About dialog's version line reads `Version 1.0.0 (<sha>)`.
- `RELEASENOTES.md` has one dated `1.0.0` section covering the application; the README has the
  callout; `docs/RELEASE.md` exists and every command in it runs against this repository.
- Nothing runs `git tag`, `git push`, `dotnet pack` or `dotnet nuget push`.

## Out of scope

- NuGet packaging; guides under `docs/guides/`.
- `SECURITY.md` and `CONTRIBUTING.md`.
- A dependency refresh.
- Tagging, merging, pushing; building the MSI.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Release-notes shape | The `dotnet-release` first-release variant, with the date and an *Installing* section | The file is empty, so the template applies; an app's notes need how to install it | GitClient's themed `## X.Y.Z — date` style (a sibling's own convention, not the house template) |
| `SECURITY.md` | Not added | The skill offers it for what is published publicly; this repository has no remote | Adding it now (a GitHub reporting route that does not exist) |
| Dependency refresh | None | First release; the coupled Avalonia set is pinned by Enigma.Avalonia.Desktop 1.3.0, and a refresh is unrelated churn in a release commit | Bumping Hosting/NLog now |
| Tag | Bare `1.0.0`, printed | No tag to match; a run never tags | `v1.0.0` |
| Push steps | Printed as conditional: "once a remote exists" | There is no `origin` yet | Omitting them; printing them unconditionally |
| Version test | `HelpDialogTests` reads `AppInfo.Version` | A release should not have to edit a test; a dedicated test pins the single `<Version>` (FEATURE-BA25 PHASE04) | Updating the literal to `1.0.0` |
| Shape | One phase | An app's first release is version, notes, README and runbook — one review (GitClient's 1.0.0 too) | The library's four phases (metadata and guides do not apply) |
