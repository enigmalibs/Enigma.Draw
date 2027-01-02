# FEATURE-A030 — Enigma editors for text fields

**Status:** DONE
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The application's text fields are editors of Enigma.Avalonia.Desktop, where it makes sense.

## Context & constraints

- Most of the inspector already uses them. Three plain `TextBox`es are left in forms: the search of the icon picker, and the signature and the literal of a UML classifier's rows.
- `BaseEditor` derives from `TextBox`: `InspectorView.CommitPendingInput` and the tests that look for a `TextBox` still find them.
- The inspector's style gives its editors a margin under them, which the rows' fields must not take.
- An editor is at least 34 high and selects its text when it takes the focus.

## Steps

1. `IconPickerView`: the search box is a `TextEditor`.
2. `InspectorView`: the signature and the literal are `TextEditor`s.

## Acceptance criteria

- The picker opens with the focus in its search box, and typing filters the icons as before.
- A signature or a literal is written when the field is left, and by a save while it is being typed.
- The rows stay aligned with the visibility list and the buttons beside them.
- No warning, and the whole suite passes.

## Out of scope

- Any change in the library.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The editor laid over the canvas | Stays a `TextBox` | It takes the size, the font and the alignment of the text it covers; an editor's frame and minimum height would move it | `MultiLineTextEditor` |
