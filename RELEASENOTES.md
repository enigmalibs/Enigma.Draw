# Enigma Draw v1.0.0 Release Notes

*Released 2026-12-21.*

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
