# FEATURE-B654-PHASE08 — Shell section on the settings page

**Item:** FEATURE-B654 — Enigma shell window
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The settings page has a *Shell* card with a row for each setting of the window's layout: the menu bar, the navigation bar and its entries, the title, the status bar and the rounded corners. A change shows around the page at once. The corners are offered on Linux only.

## Files/modules touched

- Modified: `ViewModels/SettingsPageViewModel.cs`, `Views/SettingsPageView.axaml`, `Views/SettingsPageView.axaml.cs` (in `src/Enigma.Draw.Desktop`); test `Views/SettingsPageTests`; `README.md`; `docs/done/FEATURE-B654-PHASE07.md`, `docs/roadmap.md`, `docs/plan/FEATURE-B654.md`
- Created: `docs/done/FEATURE-B654-PHASE08.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The control of the corner radius | A dropdown of every radius allowed, 0 to 16 | As the rows beside it; no value out of range can be typed, and one edited in the file is always shown |
| What the status bar's row says | That its messages show nowhere else | Off, a message such as where an export was written is not seen |

## Deviations & follow-ups

- The width under which a menu in the title bar no longer fits was measured, 937 px, and put in the record of PHASE07.
- Fix cycles used: 0 of 3.

## Documentation sweep

- `README.md`, *Features*: the theme's switch in the title bar, and the settings page with its Shell section.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1200 tests, all passed. 2 are new: every Shell row in both directions, in the window and in the file, and the radii offered.
- The whole page was looked at, from a headless capture.
