# Roadmap

Registry of every tracked work item in Enigma.Draw. Full details live in `docs/plan/<ID>.md`;
completion records live in `docs/done/<ID>.md`.

| ID               | Title                                     | Status      | Plan                          |
|------------------|-------------------------------------------|-------------|-------------------------------|
| FEATURE-0407     | App shell, tabs & diagram files           | DONE        | docs/plan/FEATURE-0407.md     |
| - PHASE01        | Solution scaffold & themed shell          | DONE        | (in FEATURE-0407.md)          |
| - PHASE02        | Diagram model & JSON file format          | DONE        | (in FEATURE-0407.md)          |
| - PHASE03        | Document tabs & file commands             | DONE        | (in FEATURE-0407.md)          |
| FEATURE-6AF2     | Canvas, viewport & selection              | DONE        | docs/plan/FEATURE-6AF2.md     |
| - PHASE01        | Rendering pipeline & canvas control       | DONE        | (in FEATURE-6AF2.md)          |
| - PHASE02        | Zoom, pan & grid                          | DONE        | (in FEATURE-6AF2.md)          |
| - PHASE03        | Selection, hit testing & undo             | DONE        | (in FEATURE-6AF2.md)          |
| - PHASE04        | Pointer & keyboard interaction            | DONE        | (in FEATURE-6AF2.md)          |
| - PHASE05        | Resize & rotate handles                   | DONE        | (in FEATURE-6AF2.md)          |
| FEATURE-E5C5     | Shapes, styling & arrangement             | DONE        | docs/plan/FEATURE-E5C5.md     |
| - PHASE01        | Shape palette & inline text editing       | DONE        | (in FEATURE-E5C5.md)          |
| - PHASE02        | Colour styles & inspector panel           | DONE        | (in FEATURE-E5C5.md)          |
| - PHASE03        | Align, distribute, pin & z-order          | DONE        | (in FEATURE-E5C5.md)          |
| - PHASE04        | Icon shapes & icon picker                 | DONE        | (in FEATURE-E5C5.md)          |
| - PHASE05        | Clipboard & context menus                 | DONE        | (in FEATURE-E5C5.md)          |
| FEATURE-F434     | Connectors                                | DONE        | docs/plan/FEATURE-F434.md     |
| - PHASE01        | Connector geometry & rendering            | DONE        | (in FEATURE-F434.md)          |
| - PHASE02        | Connect, re-attach & select               | DONE        | (in FEATURE-F434.md)          |
| - PHASE03        | Connector kinds, labels & menus           | DONE        | (in FEATURE-F434.md)          |
| FEATURE-7569     | UML class diagrams                        | DONE        | docs/plan/FEATURE-7569.md     |
| - PHASE01        | Classifier model, layout & rendering      | DONE        | (in FEATURE-7569.md)          |
| - PHASE02        | Inline UML editing on the canvas          | DONE        | (in FEATURE-7569.md)          |
| - PHASE03        | UML palette & inspector editor            | DONE        | (in FEATURE-7569.md)          |
| FEATURE-D886     | Export & copy as image                    | DONE        | docs/plan/FEATURE-D886.md     |
| - PHASE01        | SVG export & copy as SVG                  | DONE        | (in FEATURE-D886.md)          |
| - PHASE02        | PNG export, copy as image & options       | DONE        | (in FEATURE-D886.md)          |
| FEATURE-14E0     | Shortcuts reference & About dialog        | DONE        | docs/plan/FEATURE-14E0.md     |
| FEATURE-B2E9     | Creation modes for shapes & connectors    | DONE        | docs/plan/FEATURE-B2E9.md     |
| - PHASE01        | Shape placement mode with ghost           | DONE        | (in FEATURE-B2E9.md)          |
| - PHASE02        | Connector creation mode                   | DONE        | (in FEATURE-B2E9.md)          |
| - PHASE03        | Connection handles on/off setting         | DONE        | (in FEATURE-B2E9.md)          |
| FEATURE-F0D6     | Edit several shapes in the inspector      | DONE        | docs/plan/FEATURE-F0D6.md     |
| BUG-6442         | Selected connector halo misfits path      | DONE        | docs/plan/BUG-6442.md         |
| FEATURE-30F3     | Font size & family for shape text         | DONE        | docs/plan/FEATURE-30F3.md     |
| - PHASE01        | Font model, rendering & file format       | DONE        | (in FEATURE-30F3.md)          |
| - PHASE02        | Font fields in the inspector              | DONE        | (in FEATURE-30F3.md)          |
| FEATURE-55C8     | Marquee prefers shapes over connectors    | DONE        | docs/plan/FEATURE-55C8.md     |
| FEATURE-AEFA     | UML fonts, add buttons & separators       | DONE        | docs/plan/FEATURE-AEFA.md     |
| - PHASE01        | Classifier font model & layout            | DONE        | (in FEATURE-AEFA.md)          |
| - PHASE02        | Classifier font fields in inspector       | DONE        | (in FEATURE-AEFA.md)          |
| - PHASE03        | Each + adds to its own compartment        | DONE        | (in FEATURE-AEFA.md)          |
| - PHASE04        | Thinner compartment separators            | DONE        | (in FEATURE-AEFA.md)          |
| FEATURE-3876     | Resizable panels & clearer palette icons  | DONE        | docs/plan/FEATURE-3876.md     |
| - PHASE01        | Draggable panel borders                   | DONE        | (in FEATURE-3876.md)          |
| - PHASE02        | Palette icons in full contrast            | DONE        | (in FEATURE-3876.md)          |
| FEATURE-B378     | Icon picker sized to the window           | DONE        | docs/plan/FEATURE-B378.md     |
| FEATURE-5595     | Connection points along shape sides       | DONE        | docs/plan/FEATURE-5595.md     |
| - PHASE01        | End position model & outline geometry     | DONE        | (in FEATURE-5595.md)          |
| - PHASE02        | Drag an end along a shape's side          | DONE        | (in FEATURE-5595.md)          |
| - PHASE03        | Distribute & regroup connection points    | DONE        | (in FEATURE-5595.md)          |
| FEATURE-20A8     | Application icon                          | DONE        | docs/plan/FEATURE-20A8.md     |
| FEATURE-BA25     | Packaging for Windows and Linux           | DONE        | docs/plan/FEATURE-BA25.md     |
| - PHASE01        | Publish scripts                           | DONE        | (in FEATURE-BA25.md)          |
| - PHASE02        | Linux installer                           | DONE        | (in FEATURE-BA25.md)          |
| - PHASE03        | Vendor the Enigma.Msi worker              | DONE        | (in FEATURE-BA25.md)          |
| - PHASE04        | Windows MSI build script                  | DONE        | (in FEATURE-BA25.md)          |
| FEATURE-6024     | Release 1.0.0                             | DONE        | docs/plan/FEATURE-6024.md     |
| BUG-5645         | Windows package ships native symbols      | DONE        | docs/plan/BUG-5645.md         |
| FEATURE-41B6     | 1.0.0 docs for a public repository        | DONE        | docs/plan/FEATURE-41B6.md     |
| FEATURE-FFC1     | Enigma.Avalonia.Desktop 1.4.0             | DONE        | docs/plan/FEATURE-FFC1.md     |
| FEATURE-F3F9     | Latest version of the other packages      | DONE        | docs/plan/FEATURE-F3F9.md     |
| CODE-REVIEW-8D27 | [Critical] Save loses text being typed    | DONE        | docs/plan/CODE-REVIEW-8D27.md |
| CODE-REVIEW-287A | [High] Unknown enum value breaks drawing  | DONE        | docs/plan/CODE-REVIEW-287A.md |
| CODE-REVIEW-7EB2 | [High] Save As onto a file already open   | DONE        | docs/plan/CODE-REVIEW-7EB2.md |
| CODE-REVIEW-8A99 | [High] Close drops edits during a save    | DONE        | docs/plan/CODE-REVIEW-8A99.md |
| CODE-REVIEW-2F35 | [High] Save resets mode and symlinks      | DONE        | docs/plan/CODE-REVIEW-2F35.md |
| CODE-REVIEW-E937 | [Medium] ExportService does too much      | DONE        | docs/plan/CODE-REVIEW-E937.md |
| CODE-REVIEW-7000 | [Medium] Export failures are not logged   | DONE        | docs/plan/CODE-REVIEW-7000.md |
| CODE-REVIEW-6D00 | [Medium] Failed export truncates the file | DONE        | docs/plan/CODE-REVIEW-6D00.md |
| CODE-REVIEW-1F97 | [Medium] Window close failure goes unseen | DONE        | docs/plan/CODE-REVIEW-1F97.md |
| CODE-REVIEW-4308 | [Medium] SVG export can be malformed      | DONE        | docs/plan/CODE-REVIEW-4308.md |
| CODE-REVIEW-3E87 | [Medium] Free connector ends unbounded    | DONE        | docs/plan/CODE-REVIEW-3E87.md |
| CODE-REVIEW-1C9B | [Medium] PNG encoding blocks the window   | DONE        | docs/plan/CODE-REVIEW-1C9B.md |
| CODE-REVIEW-1471 | [Medium] Quadratic shape lookups          | DONE        | docs/plan/CODE-REVIEW-1471.md |
| CODE-REVIEW-B05B | [Medium] Interaction controller too big   | DONE        | docs/plan/CODE-REVIEW-B05B.md |
| CODE-REVIEW-9098 | [Low] Out-of-range values not kept        | DONE        | docs/plan/CODE-REVIEW-9098.md |
| CODE-REVIEW-2C72 | [Low] Very wide diagram fails as PNG      | DONE        | docs/plan/CODE-REVIEW-2C72.md |
| CODE-REVIEW-6427 | [Low] Carriage return in loaded labels    | DONE        | docs/plan/CODE-REVIEW-6427.md |
| CODE-REVIEW-290E | [Low] Raw exception messages shown        | DONE        | docs/plan/CODE-REVIEW-290E.md |
| CODE-REVIEW-3C48 | [Low] Launcher entry breaks on odd paths  | DONE        | docs/plan/CODE-REVIEW-3C48.md |
| CODE-REVIEW-9C5C | [Low] Start-up failure leaves no trace    | DONE        | docs/plan/CODE-REVIEW-9C5C.md |
| CODE-REVIEW-628C | [Low] Error handling services untested    | DONE        | docs/plan/CODE-REVIEW-628C.md |
| FEATURE-D5F7     | Release 1.1.0                             | DONE        | docs/plan/FEATURE-D5F7.md     |
| FEATURE-B654     | Enigma shell window                       | IN PROGRESS | docs/plan/FEATURE-B654.md     |
| - PHASE01        | Enigma.Avalonia.Desktop 1.6.0             | DONE        | (in FEATURE-B654.md)          |
| - PHASE02        | Shell window & menu bar                   | DONE        | (in FEATURE-B654.md)          |
| - PHASE03        | Shell status bar                          | DONE        | (in FEATURE-B654.md)          |
| - PHASE04        | Navigation bar & settings page            | DONE        | (in FEATURE-B654.md)          |
| - PHASE05        | The hidden diagram is left alone          | TODO        | (in FEATURE-B654.md)          |
| - PHASE06        | Title bar buttons                         | TODO        | (in FEATURE-B654.md)          |
| - PHASE07        | Shell settings                            | TODO        | (in FEATURE-B654.md)          |
| - PHASE08        | Shell section on the settings page        | TODO        | (in FEATURE-B654.md)          |
| FEATURE-A030     | Enigma editors for text fields            | TODO        | docs/plan/FEATURE-A030.md     |
| FEATURE-3B56     | Release 1.2.0                             | TODO        | docs/plan/FEATURE-3B56.md     |
