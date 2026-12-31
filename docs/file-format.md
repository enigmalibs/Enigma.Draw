# Enigma Draw file format — version 1

An Enigma Draw diagram is a UTF-8 text file (no byte-order mark) with the extension **`.edraw`** and
the MIME type **`application/x-enigma-draw`**. Its content is one JSON object, written indented with
two spaces and LF line ends, ending with a newline. Property names are camelCase; enumeration values
are camelCase strings (integers are refused).

What is **not** in the file: the zoom and pan of the view, the selection and the undo history.

## Root

| Property     | Type                     | Default         | Meaning |
|--------------|--------------------------|-----------------|---------|
| `format`     | string                   | `"enigma-draw"` | Always `"enigma-draw"`; any other value (or none) means the file is not a diagram. |
| `version`    | integer                  | `1`             | The format version. A file with a higher version is refused; below 1 is malformed. |
| `shapes`     | array of [Shape](#shape) | `[]`            | The shapes; array order is z-order, the last drawn on top. |
| `connectors` | array of [Connector](#connector) | `[]`    | The connectors, drawn above every shape. |

## Units and conventions

- Coordinates are **world units**: device-independent pixels at 100 % zoom. X grows to the right,
  **Y grows downwards**. A new diagram starts at the origin (0, 0).
- A shape's box (`x`, `y`, `width`, `height`) is its bounds **before** rotation.
- `rotation` is in degrees, **clockwise** about the box's centre, in `[0, 360)`.
- The application writes every geometry value rounded to two decimals.
- Colours are not stored as values but as names of palette entries, resolved per theme.

## Shape

Every shape is an object with a `"type"` discriminator naming its kind. Version 1 knows:

| `type`          | Record |
|-----------------|--------|
| `shape`         | [GeometricShape](#geometricshape) — a standard outline with a text. |
| `icon`          | [IconShape](#iconshape) — a glyph from the icon set, stretched over the box. |
| `umlClassifier` | [UmlClassifierShape](#umlclassifiershape) — a UML class, interface or enumeration. |

Properties common to every shape:

| Property   | Type    | Default     | Meaning |
|------------|---------|-------------|---------|
| `type`     | string  | —           | The discriminator above. Required. |
| `id`       | string  | —           | Identifier, unique among the document's shapes **and** connectors. |
| `x`        | number  | `0`         | Left edge of the unrotated box. |
| `y`        | number  | `0`         | Top edge of the unrotated box. |
| `width`    | number  | `120`       | Width of the unrotated box. |
| `height`   | number  | `60`        | Height of the unrotated box. |
| `rotation` | number  | `0`         | Degrees clockwise about the centre. |
| `color`    | string  | `"default"` | A [palette entry](#palette-entries). |
| `pinned`   | boolean | `false`     | A pinned shape is locked in place: it is not moved, resized or rotated. |

### GeometricShape

| Property       | Type   | Default       | Meaning |
|----------------|--------|---------------|---------|
| `kind`         | string | `"rectangle"` | The outline, one of the [shape kinds](#shape-kinds). |
| `cornerRadius` | number | `0`           | Corner radius of a `rectangle`; at most half its shorter side. |
| `text`         | string | `""`          | The centred, wrapped text; `\n` breaks a line. |
| `fontSize`     | number | `13`          | Size of the text, in world units (pixels at 100 %); clamped to 4–400 on load. |
| `fontFamily`   | string | absent        | Name of the font family the text is set in; absent for the default font (Inter). A family missing on the machine falls back to the default font. |

### IconShape

| Property | Type   | Default     | Meaning |
|----------|--------|-------------|---------|
| `icon`   | string | `"star"`    | The icon's name in the [Phosphor](https://phosphoricons.com) set, kebab-case (`arrow-right`). An unknown name is kept and drawn as a dashed placeholder box. |
| `weight` | string | `"regular"` | One of the [icon weights](#icon-weights). |

An icon is drawn in the theme's text colour for `default`, else in the palette entry's outline colour.
The application keeps its proportions when it is resized.

### UmlClassifierShape

| Property     | Type                             | Default   | Meaning |
|--------------|----------------------------------|-----------|---------|
| `kind`       | string                           | `"class"` | One of the [classifier kinds](#classifier-kinds). |
| `isAbstract` | boolean                          | `false`   | An abstract class: its name is drawn in italics. Only a `class` can be abstract. |
| `name`       | string                           | `"Class"` | The name, drawn bold and centred. |
| `attributes` | array of [UmlMember](#umlmember) | `[]`      | The attribute compartment of a `class` or an `interface`. |
| `operations` | array of [UmlMember](#umlmember) | `[]`      | The operation compartment of a `class` or an `interface`. |
| `literals`   | array of string                  | `[]`      | The literal compartment of an `enumeration`. |
| `fontSize`   | number                           | `12`      | Size of the member and literal rows, in world units; clamped to 4–400 on load. The name is drawn 13/12 of it, the keyword 11/12, and the rows and spacing scale with it. |
| `fontFamily` | string                           | absent    | Font family of every text of the classifier; absent for the default font (Inter). A family missing on the machine falls back to the default font. |

A classifier is drawn in UML notation: an `interface` carries `«interface»` above its name, an
`enumeration` `«enumeration»`; a line separates the compartments; a class or an interface always
shows both member compartments, even empty. The application sizes it to its content when it opens
or changes it: `height` is always the content's height, and `width` never less than the content's
width — so the values stored are only a starting point.

#### UmlMember

| Property     | Type    | Default  | Meaning |
|--------------|---------|----------|---------|
| `visibility` | string  | `"none"` | One of the [visibilities](#visibilities), drawn as its symbol before the signature. |
| `signature`  | string  | `""`     | The rest of the line: `name: Type = default` for an attribute, `name(p: T): R` for an operation. |
| `isStatic`   | boolean | `false`  | Drawn underlined. |
| `isAbstract` | boolean | `false`  | Drawn in italics. |

## Connector

| Property      | Type                           | Default     | Meaning |
|---------------|--------------------------------|-------------|---------|
| `id`          | string                         | —           | Identifier, unique among the document's shapes and connectors. |
| `kind`        | string                         | `"arrow"`   | One of the [connector kinds](#connector-kinds); line style and ends follow from it. |
| `routing`     | string                         | `"bezier"`  | `bezier` (a curve) or `straight`. |
| `source`      | [ConnectorEnd](#connectorend)  | —           | Where the connector starts. Required. |
| `target`      | [ConnectorEnd](#connectorend)  | —           | Where it goes. Required. |
| `label`       | string                         | `""`        | Text at the middle of the line. |
| `sourceLabel` | string                         | `""`        | Text near the source end (a role, a multiplicity). |
| `targetLabel` | string                         | `""`        | Text near the target end. |
| `color`       | string                         | `"default"` | A [palette entry](#palette-entries). |

### ConnectorEnd

| Property   | Type                    | Default  | Meaning |
|------------|-------------------------|----------|---------|
| `shapeId`  | string                  | absent   | The shape the end is attached to. Absent for a free end. |
| `side`     | string                  | `"auto"` | `auto`, `top`, `right`, `bottom` or `left`: the side of the shape. `auto` faces the other end. |
| `position` | number                  | absent   | Where along a fixed `side` the end sits, from 0 to 1: left to right on `top` and `bottom`, top to bottom on `left` and `right`, in the shape's own (unrotated) frame. Clamped to 0–1; dropped on an `auto` side and on a free end. Absent: the side's usual anchor. |
| `point`    | object `{ "x", "y" }`   | absent   | Position of a free end; ignored when `shapeId` is set. |

The connector's geometry is computed from the shapes it is attached to, so moving a shape never
changes the connector's record. A positioned end sits where a line across the shape at that position
first meets the outline from its side — on the curve of an ellipse, on the slanted edge of a
triangle — and keeps that place when the shape moves, resizes or turns.

## Enumerations

### Shape kinds

`rectangle`, `ellipse`, `diamond`, `triangle`, `parallelogram`, `trapezoid`, `hexagon`, `cylinder`,
`document`, `predefinedProcess`, `terminator`, `note`, `text`.

### Connector kinds

Standard: `line`, `arrow`, `doubleArrow`, `dashedLine`, `dashedArrow`.
UML: `association`, `directedAssociation`, `inheritance`, `implementation`, `dependency`,
`aggregation`, `composition`.

### Classifier kinds

`class`, `interface`, `enumeration`.

### Visibilities

`none` (no symbol), `public` (`+`), `private` (`-`), `protected` (`#`), `package` (`~`).

### Icon weights

`thin`, `light`, `regular`, `bold`, `fill`, `duotone`.

### Palette entries

`default`, `red`, `orange`, `yellow`, `green`, `teal`, `blue`, `purple`, `pink`, `gray`.

## What a reader does with an untrusted file

A file larger than **32 MiB** is refused. A file whose `format` is not `"enigma-draw"` is refused as
*not a diagram*; a higher `version` as *written by a newer version*; anything that is not valid JSON
of this shape (an unknown `type`, an enumeration value that is not exactly one of its names, nesting
deeper than 32 levels) as *malformed*. Unknown properties are ignored. The `type` of a shape may appear anywhere in its
object.

A file that parses is then normalized, in this order:

1. A shape with a missing, empty or already-used `id` is dropped (ids are unique across shapes and
   connectors).
2. A shape with a non-finite `x`, `y`, `width`, `height` or `rotation` is dropped.
3. `width` and `height` are clamped to `[10, 100000]`; `x` and `y` to `[-1000000, 1000000]`.
4. `rotation` is brought into `[0, 360)`.
5. `cornerRadius` is clamped to `[0, min(width, height) / 2]`; a null `text` becomes `""`. A null or
   blank `icon` becomes `"question"`; an icon name spelled in another case style (`ArrowRight`,
   `arrowRight`) is rewritten in kebab-case. In a classifier, a null `name` or `signature` becomes
   `""`, a null list becomes empty, null members and literals are dropped, and `isAbstract` is
   cleared unless `kind` is `class`.
6. A connector is dropped when its `id` is missing or already used, an end is missing, an end has
   neither a known `shapeId` nor a finite `point`, or both ends are attached to the same shape. An
   end naming an unknown shape but holding a finite `point` becomes a free end. The `point` of a free
   end is clamped like the position of a shape. Null labels become `""`.
7. In every text and label, `\r\n` and a lone `\r` become `\n`.

## Example

A rounded rectangle, a decision diamond and a pinned terminator, joined by a curved arrow, a straight
labelled arrow, and a dashed red arrow ending at a free point:

```json
{
  "format": "enigma-draw",
  "version": 1,
  "shapes": [
    {
      "type": "shape",
      "id": "3f9a0c21b7e4",
      "x": 40,
      "y": 40,
      "width": 140,
      "height": 60,
      "rotation": 0,
      "color": "blue",
      "pinned": false,
      "kind": "rectangle",
      "cornerRadius": 12,
      "text": "Load the file",
      "fontSize": 13
    },
    {
      "type": "shape",
      "id": "8b51d2e07a6c",
      "x": 260,
      "y": 30,
      "width": 120,
      "height": 80,
      "rotation": 0,
      "color": "yellow",
      "pinned": false,
      "kind": "diamond",
      "cornerRadius": 0,
      "text": "Valid?",
      "fontSize": 13
    },
    {
      "type": "shape",
      "id": "c02e7f4a9d13",
      "x": 440,
      "y": 45,
      "width": 100,
      "height": 50,
      "rotation": 0,
      "color": "green",
      "pinned": true,
      "kind": "terminator",
      "cornerRadius": 0,
      "text": "Done",
      "fontSize": 13
    }
  ],
  "connectors": [
    {
      "id": "51e6a8b3c0f2",
      "kind": "arrow",
      "routing": "bezier",
      "source": {
        "shapeId": "3f9a0c21b7e4",
        "side": "right"
      },
      "target": {
        "shapeId": "8b51d2e07a6c",
        "side": "left"
      },
      "label": "",
      "sourceLabel": "",
      "targetLabel": "",
      "color": "default"
    },
    {
      "id": "a7d40b9e2c58",
      "kind": "arrow",
      "routing": "straight",
      "source": {
        "shapeId": "8b51d2e07a6c",
        "side": "auto"
      },
      "target": {
        "shapeId": "c02e7f4a9d13",
        "side": "auto"
      },
      "label": "yes",
      "sourceLabel": "",
      "targetLabel": "",
      "color": "default"
    },
    {
      "id": "e19c3f7a5b06",
      "kind": "dashedArrow",
      "routing": "bezier",
      "source": {
        "shapeId": "8b51d2e07a6c",
        "side": "bottom"
      },
      "target": {
        "side": "auto",
        "point": {
          "x": 320,
          "y": 200
        }
      },
      "label": "no",
      "sourceLabel": "",
      "targetLabel": "",
      "color": "red"
    }
  ]
}
```
