# FEATURE-BA25-PHASE01 — Publish scripts

## Summary

Three scripts publish the application from any directory, as Enigma.GitClient's do: a Release
build, ReadyToRun, against an installed .NET 10 runtime.

- `packaging/linux/publish.sh` — `linux-x64`, `exec dotnet publish …`, so dotnet's exit code is the
  script's;
- `packaging/windows/publish.ps1` — `win-x64`, comment-based help, `exit $LASTEXITCODE`;
- `packaging/windows/publish.bat` — the same for a cmd prompt, with no execution policy in the way.

The result lands in `src/Enigma.Draw.Desktop/bin/Release/net10.0/<rid>/publish/`, with `app.ico`
beside the launcher (FEATURE-20A8).

## Files/modules touched

- Created: `packaging/linux/publish.sh` (mode 755)
- Created: `packaging/windows/publish.ps1`
- Created: `packaging/windows/publish.bat`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/AssemblyNameConsistencyTests.cs`
- Created: `tests/Enigma.Draw.Desktop.UnitTests/Infrastructure/RepositoryRoot.cs`

## Deviations & follow-ups

- `publish.sh`'s closing comment says where the icon lands instead of pointing at `install.sh`,
  which arrives in PHASE02 (it adds the pointer back).
- Pre-existing warnings or failures: none.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Finding the repository from a test | `Infrastructure/RepositoryRoot`, shared, looking for `Enigma.Draw.slnx` | GitClient repeats the loop in every test class; this run adds three classes that need it |
| The scripts' wording | GitClient's, with the names substituted | Already reviewed; the house wording for the Enigma apps |
| `.ps1` encoding | ASCII | Windows PowerShell 5.1 reads a BOM-less script in the ANSI code page |

## Build/test evidence

Baseline: see `docs/done/FEATURE-20A8.md` (0 warnings, 1015 passing — strict rule).

- `dotnet build Enigma.Draw.slnx`: 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx`: 1024 passed, 0 failed, green on the first run. New
  `AssemblyNameConsistencyTests`: the assembly is `Enigma.Draw.Desktop`; each of the three scripts
  names `src/Enigma.Draw.Desktop` and `-c Release -r <rid> -p:PublishReadyToRun=true`; `app.manifest`'s
  identity is the assembly's name.
- `packaging/linux/publish.sh`, started from the scratchpad directory, exited 0. The publish folder
  (60 MB, framework-dependent) holds the `Enigma.Draw.Desktop` launcher (executable) and `app.ico`,
  identical to `Assets/app.ico`.
- `file`: `publish.bat` CRLF, `publish.ps1` and `publish.sh` ASCII with LF.
- The Windows scripts were not run: there is no PowerShell or Windows here. They differ from
  Enigma.GitClient's only in the names.
- Doc sweep: no prose document covers publishing yet (the release, FEATURE-6024, writes it). Nothing
  to update.
