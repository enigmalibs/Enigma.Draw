# FEATURE-FFC1 — Enigma.Avalonia.Desktop 1.4.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-ffc1-enigma-avalonia-1-4-0`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

The application runs on Enigma.Avalonia.Desktop 1.4.0, the latest version, with the behaviour changes of that release checked against its dialogs, message bars and editors.

## Context & constraints

- 1.4.0 needs Avalonia 12.1.4 or later, which the solution already pins, and `net10.0`, its only target.
- Behaviour changes to check: a dialog takes the focus when it opens (`FocusMainButton`), dialogs are queued one after another, `ShowAsync` on an open dialog throws, a button whose command cannot execute is disabled, the numeric editors are stricter and no longer rewrite the value when the focus only passes through, `RegisterHost(null)` and `SetStorageProvider(null)` throw.

## Steps

1. `Directory.Packages.props`: `Enigma.Avalonia.Desktop` 1.3.0 → 1.4.0, and the comments that name 1.3.0.
2. Check each dialog, message bar and editor use against the changes above; adapt what depends on the old behaviour.
3. Whole suite.

## Acceptance criteria

- The solution restores and builds on 1.4.0.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- The other packages (FEATURE-F3F9).
- Adopting new controls of 1.4.0.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| One item for every package, or two | Two | The specification lists them separately, and a control library's behaviour changes deserve their own review | One commit for everything |
