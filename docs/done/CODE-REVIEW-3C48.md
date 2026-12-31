# CODE-REVIEW-3C48 — [Low] Launcher entry breaks on odd paths

## Summary

The Linux installer writes a launcher entry that works whatever the installation path holds. Paths are quoted
and escaped as the Desktop Entry Specification asks (`quote_exec`), and put into the template with a quoted
replacement, so an `&` stays an `&`. The location of the .NET runtime, written for a framework-dependent build,
goes through the same function.

## Files/modules touched

- Modified: `packaging/linux/install.sh`

## Deviations & follow-ups

- A path with a `%` needed more than the plan foresaw. The escaped entry is valid, but GLib (GNOME, Xfce) looks
  for the program before it unescapes `%%`, and finds none. Such an entry starts the application through `env`.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When to go through `env` | Only for a path with a `%`, or a pinned runtime as before | Every other entry names the application itself |

## Build/test evidence

Baseline: see `docs/done/FEATURE-FFC1.md`.

- The installer was run with `--from` a small stand-in for the application, under nine folder names, on bash 5.3.
  Each entry was checked with `desktop-file-validate` and started with `gio launch` and a file.

| Folder name | Before | After |
|---|---|---|
| `plain`, `a b` | starts | starts |
| `a&b`, `f\g` | does not start | starts |
| `100%`, `d"q` | invalid, does not start | starts |
| `c$HOME`, `` e`t` `` | invalid, starts | starts |
| all of these together | not tried | starts |

- With .NET in a folder named `dn & 5% $r`, the application gets the right `DOTNET_ROOT`.
- `uninstall.sh` removed the installation with every character in its path.
- Not tried on KDE. `dotnet build Enigma.Draw.slnx`: 0 warnings. Whole suite: 1109 passed (Core 744, Desktop 365).
