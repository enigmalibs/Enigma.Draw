# FEATURE-B654 — Enigma shell window

**Status:** IN PROGRESS
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The window is the `ShellWindow` of Enigma.Avalonia.Desktop 1.6.0: a title bar of its own with the icon, the title and three buttons, and the library's places for the menu, the navigation bar and the status bar. A new settings page holds the application's settings, with a *Shell* section that customizes the window.

## Context & constraints

- `MainWindow` is a plain `Window` that lays out its menu, status bar and three dialog hosts itself. The application has no navigation bar and no settings page: only a *Settings* menu.
- The diagrams must stay in the visual tree: the canvas and its tabs are hidden by the settings page, not replaced.
- Every Edit, Arrange, Zoom, Export, palette and inspector command works on `ActiveSession.Current`.
- `ShellWindow` has properties named `StatusBar`, `MenuBar` and `NavigationBar`: an element of the window with such a name would hide one, and warnings are errors.
- The library draws the window's corners on X11 only, where the shadow takes 40 px on each side. On Windows and macOS they are the system's. A maximised window is square.
- Core never references Avalonia: the settings have their own enums, which Desktop maps.
- `ShortcutCatalogTests` requires every key binding of the window to be in the shortcut reference.

## Decisions

| Decision | Rationale |
|---|---|
| The library's shell, and none of its right panel | Asked for. The inspector stays the application's own panel, on the diagrams page |
| By default: the menu below the title bar, the navigation bar on the left with small icons and tooltips, the title and the status bar shown | Asked for |
| Corner radius 6 | The window can have one; "relatively small", the library's own default being 8 |

## PHASE01 — Enigma.Avalonia.Desktop 1.6.0

**Status:** DONE

### Steps

1. `Directory.Packages.props`: 1.4.0 → 1.6.0, and its comment.
2. Correct whatever the new version breaks or makes wrong.

### Acceptance criteria

- No warning, and no failing test that the baseline does not have.

## PHASE02 — Shell window & menu bar

**Status:** DONE

### Steps

1. `MainWindow` derives from `ShellWindow`, with the icon in its title bar and a corner radius of 6.
2. The menu goes in `MenuBar`, below the title bar.
3. The window's three hosts are replaced by the shell's; the dialog's sizes and its Tab cycle move to `DialogHost`.

### Acceptance criteria

- The title bar shows the icon and the title, which follows the document.
- The menu is under the title bar, and every shortcut and access key works as before.
- Every dialog, its keyboard included, behaves as before.
- There is no right panel of the shell's, and no button for one.

## PHASE03 — Shell status bar

**Status:** DONE

### Steps

1. The bar is a `ShellStatusBar`: the message on the left, the zoom and the selection on the right.
2. Its items fill its height, and the message takes the room that is left.

### Acceptance criteria

- The bar shows the same items in the same order, and the zoom menu opens from it.
- A long message ends with an ellipsis and never covers the items on the right.

## PHASE04 — Navigation bar & settings page

**Status:** DONE

### Steps

1. A navigation bar added with `AddNavigationBar`: on the left, `SmallIconWithTooltip`, with *Diagrams* on top and *Settings* at the bottom.
2. The palette, the tabs and the inspector are the diagrams page.
3. The settings page: appearance, canvas and panels, export. Each row uses the ViewModels behind the menus.
4. *Settings → All Settings…* (Ctrl+,), in the shortcut reference too. Esc on the page goes back to the diagrams.

### Acceptance criteria

- The pages change by the bar, the menu and the keyboard, and the focus goes to the page shown.
- Coming back, the tab, the zoom, the selection and the panels' widths are as they were.
- Each row shows its setting, applies and saves a change at once, and follows a change made in a menu.
- Text still being typed is kept when the page changes.

## PHASE05 — The hidden diagram is left alone

**Status:** DONE

### Steps

1. `ActiveSession` has no current session while the settings page is shown.
2. What opens, shows or asks about a tab brings the diagrams page back.

### Acceptance criteria

- On the settings page no menu or shortcut changes, exports or zooms the diagram, and the status bar shows neither zoom nor selection.
- New, Open (a file already open included), next and previous tab, and the question before closing show the diagrams page.
- Saving works from both pages.

## PHASE06 — Title bar buttons

**Status:** DONE

### Steps

1. `IThemeService` says when the theme on screen changes.
2. A command switches to the other theme, and saves it as the menu does.
3. Three buttons on the right of the title bar: theme, about, settings.

### Acceptance criteria

- The theme button switches to the theme that is not on screen, from *System* too; its icon and its tooltip follow every change, the system's included.
- The About button opens the About dialog, and the settings button shows the settings page.
- Each button has a tooltip and an accessible name.

## PHASE07 — Shell settings

**Status:** TODO

### Steps

1. Core: the place of the menu, the side and the display of the navigation bar, the title, the status bar and the corner radius, with their defaults and validation.
2. Desktop: observable shell preferences, which the window follows.

### Acceptance criteria

- Each setting changes the window at once, is written, and is there at the next start.
- A settings file of 1.1 loads, with the defaults of the new keys. An unknown value is handled as for the other settings.
- With the menu in the title bar and a long title, the whole menu can be reached at the window's default width.

## PHASE08 — Shell section on the settings page

**Status:** TODO

### Steps

1. A *Shell* card with a row for each setting.
2. README, *Features*.

### Acceptance criteria

- Each row shows its setting and changes it.
- The corner radius is offered on Linux only, where it has an effect.

## Out of scope

- The right panel of the shell.
- Hiding the menu bar or a button of the title bar.
- A button that resets the settings.
- Remembering the size of the window.
- Running the window on Windows and macOS.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| What the navigation bar holds | *Diagrams*, and *Settings* in its footer | The only two places of the application | The palette as a page: it is used beside the canvas |
| How a page is changed | One is shown, the other hidden | The library's navigation service would take the canvas out of the window at each change | The navigation service |
| The *Settings* menu | Kept, with *All Settings…* added | Its entries are one click away and known | Removing it, now that there is a page |
| Diagram commands on the settings page | Disabled | Ctrl+Z or Delete would change a diagram nobody sees | Left enabled; going back to the diagrams at each one |
| What "all that" covers in the settings | Menu, navigation bar, title, status bar, corner radius | What the request describes and the shell can change | A switch for each button: they were asked for; the menu hidden: some commands are only there |
| The theme button under *System* | It sets the theme opposite to the one on screen | One click always shows an effect; the menu still offers *System* | A cycle of three |
