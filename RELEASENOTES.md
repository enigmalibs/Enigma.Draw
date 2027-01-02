# Enigma Draw v1.2.0 Release Notes

*Released 2027-01-02.*

A release about the window. It has a title bar of its own, a navigation bar and a settings page, and you choose how
they are laid out.

## New Features

### The window

- The title bar holds the icon and the title on the left and, on the right, three buttons: one switches between the
  light and the dark theme, one opens *About*, one shows the settings.
- A navigation bar on the left goes from the diagrams to the settings and back. The diagrams are as you left them:
  the tab, the zoom, the selection and the panels.
- On Linux, the corners of the window are slightly rounded. On Windows they are the system's.

### The settings page

- Every setting is on one page, from the navigation bar, the title bar, *Settings → All Settings* or Ctrl+, ; Esc
  goes back to the diagrams. The *Settings* menu is still there.
- Its *Shell* section arranges the window: the menu bar below the title bar or in it; the navigation bar on any side,
  with small or large icons, with or without titles; the title; the status bar; and, on Linux, the rounding of the
  corners.
- A change applies at once and is remembered.
- While the settings are shown, no shortcut changes the diagram behind them.

### Text fields

- The search of the icon picker and the signatures and literals of a UML class look like the other fields of the
  application.
- Every field of the inspector has the cut, copy and paste menu on a right click.

## Fixes

- After Ctrl+S while a field of the inspector was being typed in, the next key no longer replaces the whole text.

## Dependencies

| Package | From | To |
|---|---|---|
| Enigma.Avalonia.Desktop | 1.4.0 | 1.6.0 |

Every other package was already at its latest version.

## Compatibility

- Linux x64 (the installer also builds for arm64) and Windows x64, on **.NET 10**, as before.
- Diagram files: format version 1, unchanged.
- The settings of 1.1.0 are kept. The new ones start with the menu below the title bar and the navigation bar on the
  left.
- With the menu in the title bar, a window narrower than about 940 pixels may not have room for the last menus.
- The Windows MSI replaces an installed 1.1.0.

## Version

- **1.2.0**, after 1.1.0.

# Enigma Draw v1.1.0 Release Notes

*Released 2026-12-31.*

A release about not losing work. A review of the whole application found 21 issues, one critical and four of
high severity; all are fixed. Every package is at its latest version. If you use 1.0.0, upgrade: saving with
Ctrl+S while a text was still being typed wrote the old text.

## Fixes

### Saving and closing

- Text still being typed, on the canvas or in the inspector, is part of what is saved, exported or copied, and
  counts as a change when a tab or the window closes.
- *Save As* onto a file that is open in another tab is refused. The two tabs used to overwrite each other.
- A change made while a tab is being saved and closed is no longer lost: the question comes back.
- On Linux, saving keeps the permissions of a file, and a symbolic link stays one. A private diagram used to
  become readable by everyone.
- A read-only file is refused instead of being replaced.
- An error while the window closes is shown, and the window can be closed again.

### Files made elsewhere

- A diagram with a combined or padded enumeration value is refused as damaged. It used to open and then fail to
  draw or to save.
- The free end of a connector is kept within the limits of a shape's position. One very far away left the view
  blank and broke the exports.
- Windows line ends in a text are read as line breaks. The labels of connectors used to show a stray character.
- A position or a size typed beyond the limits of the file format is brought within them at once, not when the
  file is next opened.

### Export

- An export that fails leaves the previous file as it was.
- The window stays responsive while a PNG is compressed and written.
- The SVG export leaves out the control characters XML does not allow; browsers refused the whole file.
- A diagram more than 1.6 million units wide or tall exports as PNG.

### Speed

- Large diagrams respond much faster. Measured on one machine: with 5,000 shapes and as many connectors, finding
  what is under the pointer takes 14 ms instead of 188; changing the font size of 8,000 shapes takes 5 ms instead
  of 274.

### Messages and start-up

- Messages say what happened, a full disk or a file in use included, instead of showing the text of an exception.
  An unexpected error says where the log is.
- A failed export is written to the log.
- A failure to start is written to `logs/startup-error.log`, beside the log.
- The application starts for a user who has no `~/.config` folder yet.
- The Linux launcher entry works for an installation path that holds `&`, `%`, `$`, `"`, `` ` `` or `\`.
- The icon picker opens with the focus in its search box.

## Dependencies

| Package | From | To |
|---|---|---|
| Avalonia, with its Desktop, Fluent theme and Inter packages | 12.1.4 | 12.2.2 |
| Enigma.Avalonia.Desktop | 1.3.0 | 1.4.0 |
| Enigma.Icons.Avalonia, Enigma.Icons.Phosphor | 1.0.0 | 1.1.1 |
| Microsoft.Extensions.Hosting | 10.0.16 | 11.0.1 |

Enigma.Core and BouncyCastle.Cryptography are no longer installed with the application: Enigma.Avalonia.Desktop
does not need them any more.

## Compatibility

- Linux x64 (the installer also builds for arm64) and Windows x64, on **.NET 10**, as before.
- Diagram files: format version 1, unchanged. A file written by hand or by another program is checked more
  strictly, as said above.
- The Windows MSI replaces an installed 1.0.0.

## Version

- **1.1.0**, after 1.0.0.

# Enigma Draw v1.0.0 Release Notes

*Released 2026-12-29.*

The first release of **Enigma Draw**, a desktop diagram editor for Linux and Windows: flowcharts,
box-and-arrow diagrams and UML class diagrams, drawn on an infinite canvas and saved as readable JSON
`.edraw` files. Everything a diagram holds — shapes, connectors, text, colours — is edited directly on
the canvas or in the inspector beside it, with undo for every change.

## Feature overview

- **Diagrams and files** — several diagrams open at once, one per tab; *New*, *Open*, *Save*,
  *Save As* and *Close Tab*, with a question before unsaved changes are lost. Files passed on the
  command line open at start-up. The `.edraw` format (version 1) is documented in
  `docs/file-format.md`; a newer or malformed file is refused rather than half-read.
- **The canvas** — zoom (Ctrl+wheel, Ctrl++ / Ctrl+-, reset, zoom to fit), pan (middle-drag,
  Space+drag, the wheel), go to the origin, an optional grid. Click, Shift+click and the marquee
  select; the marquee picks the shapes in it, or its connectors when it holds no shape.
- **Shapes** — rectangle, ellipse, diamond, triangle, parallelogram, trapezoid, hexagon, cylinder,
  document, predefined process, terminator, note and free text, placed from the palette where you
  click. Move (with the arrows by 1, 10 or 50, or along one axis with Shift), resize (Shift keeps the
  proportions) and rotate (15° or 5° steps) with handles; text is edited in place (F2 or a
  double-click), in the font family and size you choose.
- **Icon shapes** — any of the 1,512 Phosphor icons in six weights, from a searchable picker sized to
  the window.
- **Styling and arrangement** — ten colours resolved per theme; align, distribute, bring to front,
  send to back, pin, rotate 90° and reset rotation; the inspector edits one shape or several at once.
- **Connectors** — lines, arrows, double arrows, dashed lines and arrows, and the UML relationships
  (association, directed association, inheritance, implementation, dependency, aggregation,
  composition), curved or straight, with a middle label and a label at each end. Create
  them by picking a kind and dragging between shapes, or from a shape's connection handles (which
  Settings can hide). An end attaches anywhere along a side and stays there when the shapes move;
  *Connection Points* distributes them evenly, regroups them in the middle, or makes them automatic
  again.
- **UML class diagrams** — classes, abstract classes, interfaces and enumerations with attribute,
  operation and literal compartments, edited on the canvas (Enter adds a row, Tab moves to the other
  compartment) or in the inspector, each compartment with its own add button, in the font you choose.
- **Clipboard and menus** — cut, copy, paste and duplicate, across tabs and between running
  instances; a context menu on everything, the Menu key included.
- **Export** — the diagram or the selection as PNG or SVG, or copied as PNG or SVG, at the scale,
  background and theme set in Settings.
- **The application** — light, dark or the system's theme; resizable palette and inspector panels,
  each of which can be hidden; a keyboard and mouse reference (F1); an About dialog with the version
  and the build it was cut from; the Enigma Draw icon on the window, the executable and the About
  dialog; settings and a log in the user's application-data folder.

## Installing

- **Linux:** `packaging/linux/install.sh` builds the application and installs it for the current user
  — in the desktop launcher, with its icon, and as the `enigma-draw` command; `uninstall.sh` removes
  it. No root, nothing outside `$HOME`.
- **Windows:** `packaging/windows/buildmsi.ps1` (or `buildmsi.bat`) builds
  `artifacts/Enigma.Draw.1.0.0.msi`, which installs Enigma Draw for all users with a desktop and a
  Start-menu shortcut. Later MSIs upgrade it in place.
- **Either:** `packaging/linux/publish.sh`, `packaging/windows/publish.ps1` or `publish.bat` publishes
  a ReadyToRun build for an installed .NET 10 runtime.

## Compatibility

- Linux x64 (the installer also builds for arm64) and Windows x64.
- Built on **.NET 10** and **Avalonia 12.1.4**, with Enigma.Avalonia.Desktop 1.3.0 and
  Enigma.Icons.Avalonia 1.0.0.
- The Linux installer bundles the .NET runtime unless asked not to (`--framework-dependent`). The
  MSI and the publish scripts need the .NET 10 runtime installed on the machine.
- Diagram files: format version 1.

## Version

- Initial release: **1.0.0**.
