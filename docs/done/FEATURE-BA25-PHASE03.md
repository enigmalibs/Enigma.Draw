# FEATURE-BA25-PHASE03 — Vendor the Enigma.Msi worker

## Summary

`packaging/windows/Enigma.Msi.Worker/` now holds a committed copy of the Enigma.Msi worker CLI, the
program PHASE04's `buildmsi.ps1` runs to turn the publish folder into an MSI. The copy is the
Enigma.Msi `1.7.0` net472 build (WixSharp_wix4 2.14.2), taken byte for byte from Enigma.GitClient's
vendored folder. It is still the current worker: Enigma.Msi `1.8.0` and `1.9.0` changed only the
desktop app's icons. A README beside it records what it is, where it comes from, what it needs (Windows,
.NET Framework 4.7.2, the WiX CLI), the licence of each component and how to refresh it. WixSharp's
`.wixsharp/` working folder is git-ignored.

## Files/modules touched

- Created: `packaging/windows/Enigma.Msi.Worker/` — `Enigma.Msi.Worker.exe`,
  `Enigma.Msi.Worker.exe.config`, `Enigma.Msi.dll`, `WixSharp.dll`, `WixSharp.Msi.dll`,
  `WixSharp.UI.dll`, `WixSharp.UI.WPF.dll`, `WixSharp.MsiEventHost.exe`,
  `WixToolset.Dtf.WindowsInstaller.dll`, `WixToolset.Mba.Core.dll`, `mbanative.dll`,
  `Microsoft.Bcl.AsyncInterfaces.dll`, `System.Buffers.dll`, `System.IO.Pipelines.dll`,
  `System.Memory.dll`, `System.Numerics.Vectors.dll`, `System.Runtime.CompilerServices.Unsafe.dll`,
  `System.Text.Encodings.Web.dll`, `System.Text.Json.dll`, `System.Threading.Tasks.Extensions.dll`
  (20 files)
- Created: `packaging/windows/Enigma.Msi.Worker/README.md`
- Modified: `.gitignore`

## Deviations & follow-ups

- The plan counted "21 files without its README"; there are 20, plus the README.
- The plan's GitClient precedent ran the worker with no arguments to check that it prints its usage
  and exits 2. That was not possible here: this Linux machine has no Windows, Mono or .NET Framework.
  The bytes are checked instead (below). The first `buildmsi` run on Windows exercises the worker.
- While checking `git check-attr`, the new folder was briefly marked intent-to-add (`git add -N`)
  and then unstaged with `git reset <path>`. That touched the index only, for files this dev
  created; nothing else was affected.
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Copy from GitClient's working tree or its git objects | The working tree, then each file's `git hash-object` compared with GitClient's committed blob | Proves the copy is the reviewed, committed one, not a locally modified file |
| README wording | GitClient's, with this product's MSI name, plus a *Still current at* row and a *Copied from* row | Records why a `1.7.0` build is current and where these bytes came from |

## Build/test evidence

Baseline: see `docs/done/FEATURE-20A8.md` (0 warnings, 1015 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1032 passed, 0 failed (no code changed).
- `cmp`: every file is identical to `Enigma.GitClient/packaging/windows/Enigma.Msi.Worker/`, and every
  `git hash-object` equals GitClient's `HEAD` blob.
- Enigma.Msi: `git diff --quiet 1.7.0 1.9.0 -- src/Enigma.Msi src/Enigma.Msi.Worker` exits 0
  (unchanged); tags `1.7.0` = `a7a1bfb`, `1.9.0` = `6a97d55`.
- `git check-ignore` lists no vendored file. A probe file in `.wixsharp/` is ignored by the new rule.
- `git check-attr`: the `.exe` and `.dll` files are binary. `Enigma.Msi.Worker.exe.config` is text,
  stored with LF, as in GitClient.
- Doc sweep: nothing documents the Windows build yet (FEATURE-6024 writes `docs/RELEASE.md`).
