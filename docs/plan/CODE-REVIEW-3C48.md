# CODE-REVIEW-3C48 — [Low] Launcher entry breaks on odd paths

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3c48-launcher-paths`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

The Linux launcher entry works for any home directory.

## Finding

**Severity** — Low

**Locations**

- `packaging/linux/install.sh:213`
- `packaging/linux/install.sh:228`
- `packaging/linux/install.sh:240`

**Why it matters** — since bash 5.2 an `&` in the replacement text stands for the matched text, and the desktop-entry format gives `%`, `"`, `` ` ``, `$` and `\` a meaning of their own. Such a path gives an entry that does nothing.

**Evidence** — reproduced with bash 5.3: `/home/a&b` becomes `/home/a@EXEC@b`.

**Recommended fix** — quote the replacement and escape the path.

**Rule** — review-standards `reference/security.md` *Injection*; Desktop Entry Specification, *The Exec key*.

## Steps

1. An escaping function for a quoted `Exec` argument; quote the replacement.
2. Run the installer into scratch directories with such names and check with `desktop-file-validate` where it exists.

## Acceptance criteria

- An installation under a path with `&`, `%`, `$` and a space has a valid entry that names the launcher.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Paths with a line break.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Test | A run of the installer with `--from`, as evidence | The repository has no shell test framework | Adding one |
