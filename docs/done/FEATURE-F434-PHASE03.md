# FEATURE-F434-PHASE03 — Connector kinds, labels & menus

## Summary

**Palette.** A *Connectors* group lists the five standard and seven UML kinds as thumbnail buttons
(`ConnectorThumbnail`), plus a Bezier / Straight switch. The kind and routing chosen are the next
connector's and are applied to any selected connectors; the active ones are marked in the
selection colour. Both belong to each document and follow the tab shown.

**Inspector.** With only connectors selected, the inspector offers a kind list with thumbnails,
routing radio buttons and *Reverse direction*. A single connector also gets its three labels. A
selection mixing shapes and connectors shows the colours only.

**Context menu.** A right-click on a connector opens the connector menu: Delete, Kind ▸ (two groups),
Routing ▸, Reverse Direction, Edit Label, Colour ▸. Its commands come from the new
`ConnectorCommandsViewModel` (`MainWindowViewModel.Connectors`).

**Label editing.** Double-clicking a connector, or F2 with one connector selected, edits its middle
label in place, on one line.

**Core.** `ConnectorCatalog`, plus the editor operations `SetConnectorKind`, `SetConnectorRouting`,
`ReverseConnectors` and `SetConnectorLabels`, one undo step each.

## Files/modules touched

Created:
- `src/Enigma.Draw.Core/Connectors/ConnectorCatalog.cs`
- `src/Enigma.Draw.Desktop/Controls/ConnectorThumbnail.cs`
- `src/Enigma.Draw.Desktop/ViewModels/ConnectorCommandsViewModel.cs`
- Core tests: `Connectors/ConnectorCatalogTests`, `Editing/DiagramEditorConnectorTests`,
  `Interaction/TextEditingConnectorTests`
- Desktop tests: `ViewModels/{PaletteViewModelConnectorTests,InspectorViewModelConnectorTests,ConnectorCommandsViewModelTests}`,
  `Controls/ConnectorThumbnailTests`

Modified:
- `src/Enigma.Draw.Core/Editing/DiagramEditor.cs`, `src/Enigma.Draw.Core/Interaction/{TextEditing,InteractionController}.cs`
- `src/Enigma.Draw.Desktop/Controls/ShapeThumbnail.cs` (its renderer is shared)
- `src/Enigma.Draw.Desktop/ViewModels/{PaletteViewModel,InspectorViewModel,MainWindowViewModel}.cs`
- `src/Enigma.Draw.Desktop/Views/{PaletteView.axaml,InspectorView.axaml,DiagramView.axaml,DiagramView.axaml.cs}`
- `src/Enigma.Draw.Desktop/Extensions/ServiceCollectionExtensions.cs`
- `tests/Enigma.Draw.Desktop.UnitTests/Views/{ContextMenuTests,PaletteViewTests}.cs`
- `docs/roadmap.md`, `docs/plan/FEATURE-F434.md`

## Deviations & follow-ups

- **Inspector property names.** The kind property is `ConnectorKind`, of type `ConnectorTemplate?`;
  routing is `IsBezier` / `IsStraight`. Both are two-way, and the radio button that gets unchecked
  changes nothing.
- **Mixed selections.** `HasShapes` and `IsMultipleShapes` now count only shape-only selections, so
  a mixed selection hides the Pinned box and the Arrange section ("colour section only"). The
  heading reads `N connectors` or `N elements`.
- **Menu construction.** The Kind and Routing submenus are filled in code, like Colour, so a
  separator can sit between the two kind groups. Each item uses the window's `MenuChoiceItem`
  theme, with a plain radio item as fallback.
- **Thumbnail routing.** The thumbnail draws between two free points, so Bezier and Straight look
  the same in it, as the plan describes. The routing switch is labelled with text.
- **Not checked by hand.** Manual checks were not performed in this unattended run. Headless tests
  cover the palette buttons, every thumbnail and the connector menu.

## Decisions taken at build time

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the active kind or routing is marked | `EnigmaSelectionBrush` background on the button | The plan's brush; no toggle state to keep in sync | `ToggleButton` with two-way `IsChecked` |
| Shift+Enter in a label editor | Commits | A label is one line | Insert a line break |
| Kind change with no connector selected | Sets only the active kind (no undo step) | Choosing a tool is not an edit | Also record an undo step |

## Build/test evidence

Baseline: see `docs/done/FEATURE-0407-PHASE01.md` (empty — strict rule).

- `dotnet build Enigma.Draw.slnx` — 0 warnings, 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` — 641 passed, 0 failed (40 new). No fix cycle.
- Doc sweep: no document covers the palette, inspector or menus beyond the plans, and there is no
  format change, so nothing was edited.
