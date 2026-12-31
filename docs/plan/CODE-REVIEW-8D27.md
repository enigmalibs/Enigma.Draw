# CODE-REVIEW-8D27 — [Critical] Save loses text being typed

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-8d27-pending-text`
**Run:** feature/2026-12-31-release-1-1-0

## Objective

What the user has typed is part of the diagram when it is saved, closed, exported or left for another tab.

## Finding

**Severity** — Critical

**Locations**

- `src/Enigma.Draw.Desktop/ViewModels/WorkspaceViewModel.cs:223`
- `src/Enigma.Draw.Desktop/ViewModels/WorkspaceViewModel.cs:265`
- `src/Enigma.Draw.Desktop/Views/MainWindow.axaml.cs:27`
- src/Enigma.Draw.Desktop/Views/DiagramView.axaml.cs (`Commit`)
- src/Enigma.Draw.Desktop/Views/InspectorView.axaml (`UpdateSourceTrigger=LostFocus`)

**Why it matters** — the in-place editor and the inspector fields reach the document when they lose the focus. Ctrl+S does not move the focus: the old text is written, the tab shows no unsaved change, and closing the window then drops the new text without a question.

**Evidence** — reproduced headless: type over `Old`, press Ctrl+S, the file holds `Old`, `IsDirty` is false and the window closes without asking. The same happens in the inspector's text field.

**Recommended fix** — commit the pending input before a save, a close, an exit, an export or a change of tab.

**Rule** — review-standards severity scale (data loss in normal use).

## Steps

1. `ActiveSession` gains `CommitPendingInput()`, which runs a handler the window supplies.
2. The window's handler commits the in-place editor and the focused inspector field.
3. `WorkspaceViewModel` calls it before Save, Save As, Close, Close All, New, Open and a tab change; `MainWindow.OnClosing` before it asks whether there is anything to save; the exports and copies before they read the document.
4. Tests on the real window: Ctrl+S from the in-place editor and from an inspector field, and a window close.

## Acceptance criteria

- Text typed and not yet committed is in the file after Ctrl+S, in the in-place editor and in the inspector.
- Closing the window with text pending asks about unsaved changes.
- `dotnet build Enigma.Draw.slnx` has no warning and the whole suite passes.

## Out of scope

- Autosave and crash recovery.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where to put the hook | `ActiveSession` | Every command involved already depends on it | A new service in five constructors; committing on every key stroke, which would fill the undo history |
