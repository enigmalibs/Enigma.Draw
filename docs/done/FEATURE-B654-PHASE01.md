# FEATURE-B654-PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

Enigma.Avalonia.Desktop goes from 1.4.0 to 1.6.0. No other package moves, and no code had to change. The inspector's fields take the editors' new look of 1.5.0: a semi-bold title, smaller corners and a band of its own for the unit.

## Files/modules touched

- Modified: `Directory.Packages.props`, `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`
- Created: `docs/done/FEATURE-B654-PHASE01.md`

## Decisions taken at build time

None beyond the plan.

## Deviations & follow-ups

- Fix cycles used: 0 of 3.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- **Baseline of the run**, at the planning commit: full rebuild, 0 warnings, 0 errors; 1130 tests (Core 744, Desktop 386), all passed.
- **This dev:** 0 warnings, 0 errors; 1130 tests, all passed.
- The window was looked at in both themes, from a headless capture with a UML classifier selected.
- From here on the suites run in parallel processes, the Desktop one split by namespace, and the totals are added up.
