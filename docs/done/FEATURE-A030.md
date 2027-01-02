# FEATURE-A030 — Enigma editors for text fields

**Item:** FEATURE-A030 — Enigma editors for text fields
**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The last three plain text boxes of the application's forms are `TextEditor`s of Enigma.Avalonia.Desktop: the search of the icon picker, and the signatures and the literals of a UML classifier. Every editor has the cut, copy and paste menu of a text box, which the library's do not. A save made while a field of the inspector is being typed in leaves the caret where it was.

## Files/modules touched

- Modified: `App.axaml`, `Views/IconPickerView.axaml`, `Views/InspectorView.axaml`, `Views/InspectorView.axaml.cs` (in `src/Enigma.Draw.Desktop`); test `Views/InspectorViewTests`; `docs/roadmap.md`, `docs/plan/FEATURE-A030.md`
- Created: `docs/done/FEATURE-A030.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The right-click menu | FluentTheme's, given to every editor in `App.axaml` | The three fields would have lost it; the inspector's other editors gain it |
| A click in the three fields | Puts the caret where it points, as before, instead of selecting the text | They are clicked to be corrected |
| The caret after a save | Put back after the library's own selection | An editor selects its text once it has the focus, so the next key replaced what was typed. The fields that were editors already had this fault |

## Deviations & follow-ups

- The plan says that the inspector's styles give its editors a margin under them. They do not: an editor's style key is `BaseEditor`, so the selectors `editors|TextEditor` and `editors|DoubleEditor` match nothing. They are left as they are: making them work would change the inspector's layout, and is a choice of its own.
- Fix cycles used: 2 of 3. First, new tests named properties the model does not have; then the caret, and the visibility list two pixels above its signature.

## Documentation sweep

- No document names the kind of a field.

## Build/test evidence

- Baseline: `FEATURE-B654-PHASE01`.
- 0 warnings, 0 errors; 1205 tests, all passed. 5 are new: the rows line up with what is beside them, a field committed while it is typed in keeps its caret, and every editor of the inspector has the menu.
- The inspector and the icon picker were looked at, from a headless capture.
