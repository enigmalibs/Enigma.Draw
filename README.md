# Enigma.Draw

**Enigma Draw** is a desktop diagram editor for **Linux** and **Windows**, built with
[Avalonia](https://avaloniaui.net/) 12 on .NET 10: flowcharts, box-and-arrow diagrams and UML class
diagrams on an infinite canvas, saved as readable JSON `.edraw` files.

> **What's new in 1.1** — the 21 issues found by a review of the whole application are fixed, among them
> four ways to lose work; large diagrams respond much faster; every package is at its latest version.
> See [RELEASENOTES.md](RELEASENOTES.md).

## Features

- Several diagrams at once, one per tab, with a question before unsaved changes are lost; files
  named on the command line open at start-up
- An infinite canvas: zoom, pan, zoom to fit, an optional grid, click and marquee selection, undo and
  redo for every change
- Thirteen shapes — rectangle, ellipse, diamond, triangle, parallelogram, trapezoid, hexagon, cylinder,
  document, predefined process, terminator, note, text — placed from the palette, moved, resized and
  rotated with handles, their text edited in place in the font and size you choose
- Icon shapes: any of the 1,512 Phosphor icons, in six weights, from a searchable picker
- Ten colours that follow the theme; align, distribute, z-order, pin and rotate; the inspector edits
  one shape or several
- Connectors — plain, arrowed, dashed and the UML relationships, curved or straight, with three
  labels — drawn between shapes from the palette or from a shape's connection handles; an end
  attaches anywhere along a side and stays there, and the connection points of a shape can be
  distributed, regrouped or made automatic again
- UML class diagrams: classes, abstract classes, interfaces and enumerations, with their compartments
  edited on the canvas or in the inspector
- Cut, copy, paste and duplicate, across tabs and between running instances; a context menu on
  everything
- Export the diagram or the selection as PNG or SVG, or copy it as either
- Light, dark or the system's theme, switched from the title bar; resizable, hideable side panels; a
  keyboard and mouse reference on F1
- A settings page on Ctrl+, — its *Shell* section arranges the window: the menu bar below the title bar
  or in it, the navigation bar on any side with small or large icons, the title, the status bar and, on
  Linux, the rounding of the corners

## Installing

### Linux

```bash
packaging/linux/install.sh              # --help lists the options
```

It builds the application from this repository, with the .NET runtime bundled, and installs it for
the current user — no root, nothing outside `$HOME`:

| What | Where |
|---|---|
| the application | `~/.local/share/enigma-draw` |
| the command | `~/.local/bin/enigma-draw` (`enigma-draw diagram.edraw` opens a diagram) |
| the launcher entry, "Enigma Draw" | `~/.local/share/applications/enigma-draw.desktop` |
| the icon, eight sizes | `~/.local/share/icons/hicolor/<N>x<N>/apps/enigma-draw.png` |

`packaging/linux/uninstall.sh` removes exactly those, and leaves your settings and log in
`~/.config/Enigma.Draw` alone. It needs the .NET 10 SDK to build; `--from <dir>` installs a folder
published elsewhere instead.

### Windows

```powershell
packaging\windows\buildmsi.ps1          # or buildmsi.bat from a cmd prompt
```

It builds `artifacts\Enigma.Draw.X.Y.Z.msi`, which installs **Enigma Draw** for all users under
`%ProgramFiles%\Enigma Draw`, with a shortcut on the desktop and one in the Start menu; a later MSI
upgrades it in place. The script runs `git clean -dxf` first — every file git does not track is
deleted — and needs git, the .NET 10 SDK and the WiX CLI (`dotnet tool install --global wix`). The
installed application needs the .NET 10 runtime.

### Publishing only

`packaging/linux/publish.sh`, `packaging/windows/publish.ps1` and `publish.bat` publish a Release,
ReadyToRun build for an installed .NET 10 runtime, from any directory, into
`src/Enigma.Draw.Desktop/bin/Release/net10.0/<rid>/publish/`.

## Building from source

```bash
dotnet build Enigma.Draw.slnx
dotnet test --solution Enigma.Draw.slnx
dotnet run --project src/Enigma.Draw.Desktop
```

The .NET 10 SDK is the only requirement. `Enigma.Draw.Core` holds the diagram model, its file format,
editing, geometry and rendering description, with no UI dependency; `Enigma.Draw.Desktop` is the
Avalonia application.

## File format

A diagram is one JSON object in a UTF-8 `.edraw` file, documented field by field in
[docs/file-format.md](docs/file-format.md). Sample diagrams are in `docs/samples/`.

## License

MIT — see [LICENSE.md](LICENSE.md).
