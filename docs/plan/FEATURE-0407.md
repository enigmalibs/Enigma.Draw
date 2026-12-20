# FEATURE-0407 — App shell, tabs & diagram files

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** `feature/feature-0407-<phase>-<slug>` (one per phase)
**Run:** feature/2026-12-20-feature-0407-plus-6

## Objective

Lay the foundation of **Enigma.Draw**, a cross-platform Avalonia 12 diagram editor in the spirit of
draw.io:

1. a solution that builds clean and runs a themed (dark + light) window with a menu bar;
2. the diagram document model and its JSON file format (`.edraw`), read and written safely;
3. document tabs with New / Open / Save / Save As / Close, unsaved-changes prompts, and the files
   named on the command line opened at start-up — which is what a file association hands the app.

The canvas, shapes, connectors, UML and export are later items. This one ends with a window that
opens, lists and saves diagram files without drawing them yet.

## Context & constraints

- **Greenfield.** The repository holds only `README.md` (`# Enigma.Draw`) on `main`.
- **The whole product, in build order** (each is its own plan file):
  `FEATURE-0407` shell, model, tabs · `FEATURE-6AF2` canvas, viewport, selection ·
  `FEATURE-E5C5` shapes, styling, arrangement · `FEATURE-F434` connectors ·
  `FEATURE-7569` UML class diagrams · `FEATURE-D886` export · `FEATURE-14E0` shortcuts & About.
- **Source reused** (sibling repository, read-only): `../Enigma.TextEditor` @ `097a1c3`
  (`/home/jo/Dev/EnigmaLibs/Enigma.TextEditor`). "Port" below means: copy the file, rename the
  namespace `Enigma.TextEditor` → `Enigma.Draw`, and remove what the step says to remove. Never edit
  the sibling.
- **Skill templates**: `git-repo-hygiene/templates/*`, `dotnet-solution-config/templates/*`,
  `dotnet-solution-setup/templates/*`. Copy as LF, create only if missing.
- **Architecture rules — they hold for every Enigma.Draw item:**
  1. `Enigma.Draw.Core` never references Avalonia. Model, serialization, geometry, editing and
     interaction logic, the rendering description and the SVG writer live there and are unit-tested
     without a UI. `Enigma.Draw.Desktop` holds Avalonia only: views, controls, ViewModels, services.
  2. The document model is **immutable** (records + `System.Collections.Immutable`). Every edit
     produces a new `DiagramDocument`; undo/redo is a stack of documents; "dirty" is a reference
     comparison with the document last saved.
  3. `using` directives sit at file scope, above the `namespace` line, in every file (inside a
     namespace starting with `Enigma.`, the name `Avalonia` resolves against `Enigma.Avalonia.*`).
  4. MVVM with CommunityToolkit.Mvvm and **no source generators**; services and ViewModels come from
     the `IHost` container; no `new`-ing services.
  5. World units are device-independent pixels at 100 % zoom, Y down. Every geometry value written
     into a document is rounded to 2 decimals (`GeometryRounding.Round`).
  6. UI text is English literals, as in the sibling. Public types carry XML doc comments.
  7. Build has zero warnings (C# and `AVLN*`); `dotnet test --solution Enigma.Draw.slnx` is green.

## Decisions

| Decision | Rationale |
|---|---|
| Projects: `src/Enigma.Draw.Core` (net10.0 library), `src/Enigma.Draw.Desktop` (net10.0 `WinExe`), `tests/Enigma.Draw.Core.UnitTests`, `tests/Enigma.Draw.Desktop.UnitTests` | The sibling apps' shape. Core is app-internal, so it targets net10.0 alone (documented deviation in the csproj, as in the sibling) |
| Package pins = the sibling's today: Avalonia set 12.1.4 (`Avalonia`, `.Desktop`, `.Themes.Fluent`, `.Fonts.Inter`, `.Headless`, `.Skia`), `AvaloniaUI.DiagnosticsSupport` 2.2.3, `Enigma.Avalonia.Desktop` 1.3.0, `Enigma.Icons.Avalonia` 1.0.0, `Enigma.Configuration` 1.0.0, `Enigma.Logging.NLog` 1.0.0, `Microsoft.Extensions.Hosting` 10.0.16, `xunit.v3` 4.0.4, `Microsoft.Testing.Extensions.CodeCoverage` 18.12.0 | One coupled set already proven together in five sibling apps. `Avalonia.Headless.XUnit` is not used (it pins xunit.v3 3.x); the sibling's own `HeadlessAvaloniaFixture` is ported |
| Product: display name "Enigma Draw", app-data folder `Enigma.Draw`, version `0.1.0` | Sibling naming |
| File extension `.edraw`, MIME type `application/x-enigma-draw`, UTF-8 JSON, indented, LF | A unique extension is what a file association needs; indented JSON diffs well |
| JSON root carries `"format": "enigma-draw"` and `"version": 1`; a higher version is refused | Lets later versions migrate, and tells a stray `.json` from a diagram |
| Polymorphic shapes through `System.Text.Json` `[JsonPolymorphic]` with a `"type"` discriminator; enums as camelCase strings | In-box, no package; readable files |
| Loaded files are untrusted: 32 MiB cap, then `DiagramValidator.Normalize` drops or clamps invalid elements | A hand-edited or corrupt file must not crash or hang the app |
| Saves are atomic (temporary file beside the target, flushed, moved over it) | A crash or full disk never truncates a diagram |
| A start-up argument naming a missing file is reported, not opened as a new document | A diagram is not typed into existence the way a text buffer is |
| Closing the last tab leaves an empty workspace with a hint; start-up without files opens `Untitled-1` | The sibling's behaviour |
| View state (zoom, pan), selection and undo history are not saved in the file | Keeps files stable under version control |

## PHASE01 — Solution scaffold & themed shell

**Status:** DONE
**Branch:** `feature/feature-0407-phase01-solution-scaffold`

### Steps

1. Root files, created only if missing, from the skill templates as LF:
   - `.gitignore`, `.gitattributes` (git-repo-hygiene);
   - `.editorconfig`, `Directory.Build.props` (authors "Josué Clément", year 2026),
     `Directory.Packages.props` with the pins of the *Decisions* table grouped Core / Desktop /
     Hosting & logging / Tests (copy the sibling's comments where they still apply),
     `global.json` (SDK `10.0.100`, `rollForward: latestFeature`, MTP runner);
   - `LICENSE.md` (MIT, 2026, Josué Clément), empty `RELEASENOTES.md`. `README.md` stays as it is.
2. `Enigma.Draw.slnx` with `/src/` and `/tests/` folders and the four projects.
3. `src/Enigma.Draw.Core/Enigma.Draw.Core.csproj` — model it on the sibling's Core csproj
   (`net10.0`, `RootNamespace`, `<Version>0.1.0</Version>`, `Enigma.Configuration`,
   `InternalsVisibleTo` the Core test project, the TFM-deviation comment). Files:
   - `AppInfo.cs`, `ProductVersion.cs` — ported; `DisplayName = "Enigma Draw"`,
     `AppDataFolderName = "Enigma.Draw"`;
   - `Configuration/ConfigLoadResult.cs`, `Configuration/ConfigRecovery.cs` — ported unchanged;
   - `Settings/AppTheme.cs` — ported;
   - `Settings/AppSettings.cs` — one property: `AppTheme Theme` (default `System`,
     `[EnumDataType(typeof(AppTheme))]`);
   - `Settings/AppSettingsValidator.cs`, `Settings/SettingsLoader.cs` — ported;
   - `Settings/AppPaths.cs` — only `SettingsFileName`, `QuarantinedSettingsFileName`,
     `LogsFolderName`, `LogFileName`, `SettingsFile`, `LogFile`.
4. `src/Enigma.Draw.Desktop/Enigma.Draw.Desktop.csproj` — the sibling's Desktop csproj minus the
   AvaloniaEdit references, `ApplicationIcon`, the `Assets` items and the `app.ico` copy. Files:
   - `app.manifest` — ported, assembly name `Enigma.Draw.Desktop`;
   - `Program.cs` — `Main` runs `BuildAvaloniaApp().StartWithClassicDesktopLifetime(args)`;
     `BuildAvaloniaApp` as in the sibling (`UsePlatformDetect`, `WithDeveloperTools` under `DEBUG`,
     `WithInterFont`, `LogToTrace`). No instance forwarding, no exception hooks here;
   - `App.axaml` — `<FluentTheme />` in `Application.Styles`; the Enigma dictionary as a
     `ResourceInclude` of `avares://Enigma.Avalonia.Desktop/Themes/Fluent.axaml` in
     `Application.Resources`. No `RequestedThemeVariant` attribute;
   - `App.axaml.cs` — `OnFrameworkInitializationCompleted` for the classic desktop lifetime only:
     load settings (`SettingsLoader.Load(AppPaths.SettingsFile)`), set `RequestedThemeVariant` from
     them, `BuildHost`, `host.Start()`, resolve `MainWindow` + `MainWindowViewModel`,
     `RegisterHosts`, assign `desktop.MainWindow`, install the error reporter (below), log
     "started", and on `desktop.Exit` stop and dispose the host. Two `internal static` members as in
     the sibling: `BuildHost(Application application, ConfigLoadResult<AppSettings> settings, string
     logFilePath)` and `RegisterHosts(IServiceProvider services, MainWindow window)` (three
     `RegisterHost` calls + two `SetStorageProvider` calls);
   - `Extensions/ServiceCollectionExtensions.cs` — C# 14 extension block on `IServiceCollection`:
     `AddEnigmaServices()` (the six library services), `AddAppSettings(...)`,
     `AddAppLogging(string logFilePath)` (ported: providers cleared, NLog daily file, 14 days),
     `AddShell()` (window, ViewModels and the services below, all singletons);
   - `Extensions/TaskExtensions.cs` — extension block on `Task`: `void Forget(IErrorReporter
     reporter)`; a faulted task's exceptions go to `reporter.Report(exception, "background")`;
   - `Services/IThemeService.cs`, `ThemeService.cs` — ported;
   - `Services/IMessageService.cs`, `MessageService.cs` — `Task ShowErrorAsync(string title, string
     message)` through `IContentDialogService.ShowMessageAsync`;
   - `Services/ISettingsWriter.cs`, `SettingsWriter.cs` — ported;
   - `Services/IErrorReporter.cs`, `ErrorReporter.cs` — `void Report(Exception exception, string
     source)`: logs at Error, then starts (does not await) an InfoBar with severity `Error`, title
     "Something went wrong" and the exception message. `App` wires
     `Dispatcher.UIThread.UnhandledException` (report, `e.Handled = true`),
     `TaskScheduler.UnobservedTaskException` (report, `SetObserved`) and
     `AppDomain.CurrentDomain.UnhandledException` (log only);
   - `ViewModels/MenuChoice.cs` — ported;
   - `ViewModels/SettingsMenuViewModel.cs` — `IReadOnlyList<MenuChoice> ThemeChoices` (System, Dark,
     Light); choosing one sets `AppSettings.Theme`, calls `IThemeService.Apply`, saves through
     `ISettingsWriter`, then `MenuChoice.Refresh`;
   - `ViewModels/MainWindowViewModel.cs` — `string Title` ("Enigma Draw"), `SettingsMenuViewModel
     Settings`, `RelayCommand ExitCommand` (closes the main window through the classic lifetime);
   - `Views/MainWindow.axaml(.cs)` — native decorations, 1200×800, min 720×480,
     `Background="{DynamicResource EnigmaBackgroundBrush}"`, `x:DataType="vm:MainWindowViewModel"`.
     Root `Panel` holding a `DockPanel` (top: `Border.menuBar` with a `Menu` — *File → Exit*,
     *Settings → Theme* bound to `Settings.ThemeChoices` through a `MenuChoiceItem` `ControlTheme`
     as in the sibling; bottom: `Border.statusBar`, empty; fill: an empty `Panel x:Name="Content"`),
     then the three hosts last: `ContentDialog x:Name="HostDialog"` (`DialogMinWidth="360"`,
     `DialogMaxWidth="860"`, `DialogMaxHeight="640"`), `Overlay x:Name="HostOverlay"`,
     `InfoBar x:Name="HostInfoBar"`. Port the `menuBar` and `statusBar` styles.
5. Test projects (csproj modelled on the sibling's two):
   - Core: `AppInfoTests`, `ProductVersionTests` (ported), `AppSettingsTests` (default theme),
     `SettingsLoaderTests` (missing file → defaults; valid file; corrupt file quarantined);
   - Desktop: `Infrastructure/HeadlessAvaloniaFixture.cs` (ported, with `HeadlessCollection`),
     `Infrastructure/TempFolder.cs` (ported), fakes `FakeSettingsWriter`, `FakeThemeService`,
     `FakeMessageService`; `CompositionRootTests` (every type registered by `AddEnigmaServices` and
     `AddShell` resolves from `App.BuildHost`); `MainWindowTests` (the window holds a `Menu` and the
     three hosts); `ThemeServiceTests`; `SettingsMenuViewModelTests` (choosing Dark applies, saves
     and marks only Dark as current).

### Acceptance criteria

- `dotnet build Enigma.Draw.slnx` succeeds with 0 warnings and 0 errors.
- `dotnet test --solution Enigma.Draw.slnx` passes.
- `grep -r "Avalonia" src/Enigma.Draw.Core --include=*.csproj` finds nothing.
- Running the Desktop project shows a native-titled window with a menu bar and a status bar in the
  system theme; *Settings → Theme → Dark / Light* repaints at once and survives a restart;
  *File → Exit* closes it. `settings.json` and `logs/app.log` appear under the per-user
  application-data folder `Enigma.Draw`.

## PHASE02 — Diagram model & JSON file format

**Status:** DONE
**Branch:** `feature/feature-0407-phase02-diagram-model-json`

### Steps

1. `Core/Geometry/` — `readonly record struct`s over `double`:
   - `Point2D(double X, double Y)`: `+`, `-`, `*` by a scalar, `Length`, `DistanceTo`;
   - `Size2D(double Width, double Height)`;
   - `Rect2D(double X, double Y, double Width, double Height)`: `Left`, `Top`, `Right`, `Bottom`,
     `Center`, `Contains(Point2D)`, `Intersects(Rect2D)`, `Union(Rect2D)`, `Inflate(double)`,
     `static FromPoints(Point2D, Point2D)`, `static Bounding(IEnumerable<Point2D>)`;
   - `Matrix2D(double M11, double M12, double M21, double M22, double OffsetX, double OffsetY)`,
     row-vector convention identical to `Avalonia.Matrix`
     (`x' = x·M11 + y·M21 + OffsetX`, `y' = x·M12 + y·M22 + OffsetY`): `Identity`,
     `CreateTranslation`, `CreateScale`, `CreateRotation(double degrees, Point2D center)` (positive =
     clockwise on screen), `operator *` (left operand applied first), `Transform(Point2D)`,
     `TryInvert(out Matrix2D)`;
   - `Angles.Normalize(double degrees)` → `[0, 360)`, `Angles.ToRadians`;
   - `GeometryRounding.Round(double)` → `Math.Round(value, 2, MidpointRounding.AwayFromZero)`.
2. `Core/Model/` — immutable records, properties `init`, every one with a default:
   - `enum ShapeColor { Default, Red, Orange, Yellow, Green, Teal, Blue, Purple, Pink, Gray }`;
   - `enum ShapeKind { Rectangle, Ellipse, Diamond, Triangle, Parallelogram, Trapezoid, Hexagon,
     Cylinder, Document, PredefinedProcess, Terminator, Note, Text }`;
   - `abstract record Shape`: `required string Id`, `double X`, `Y`, `Width`, `Height` (the bounds
     before rotation), `double Rotation` (degrees clockwise about the centre), `ShapeColor Color`,
     `bool Pinned`; `[JsonIgnore] Rect2D Bounds`, `[JsonIgnore] Point2D Center`;
     `const double MinSize = 10`. Attributes: `[JsonPolymorphic(TypeDiscriminatorPropertyName =
     "type")]`, `[JsonDerivedType(typeof(GeometricShape), "shape")]`;
   - `sealed record GeometricShape : Shape`: `ShapeKind Kind`, `double CornerRadius`,
     `string Text = ""`;
   - `enum AnchorSide { Auto, Top, Right, Bottom, Left }`, `enum ConnectorRouting { Bezier,
     Straight }`, `enum ConnectorKind { Line, Arrow, DoubleArrow, DashedLine, DashedArrow,
     Association, DirectedAssociation, Inheritance, Implementation, Dependency, Aggregation,
     Composition }`;
   - `sealed record ConnectorEnd`: `string? ShapeId`, `AnchorSide Side`, `Point2D? Point` (used when
     `ShapeId` is null);
   - `sealed record Connector`: `required string Id`, `ConnectorKind Kind = Arrow`,
     `ConnectorRouting Routing = Bezier`, `required ConnectorEnd Source`, `required ConnectorEnd
     Target`, `string Label = ""`, `SourceLabel = ""`, `TargetLabel = ""`, `ShapeColor Color`;
   - `sealed record DiagramDocument`: `const string FormatName = "enigma-draw"`, `const int
     CurrentVersion = 1`, `string Format`, `int Version`, `ImmutableList<Shape> Shapes` (list order
     is z-order, last on top), `ImmutableList<Connector> Connectors`, `static Empty`;
   - `static IdGenerator.NewId()` → 12 lowercase hex characters from a `Guid`.
3. `Core/Serialization/`:
   - `DiagramFileType`: `Extension = ".edraw"`, `MimeType = "application/x-enigma-draw"`,
     `DisplayName = "Enigma Draw diagram"`, `MaximumBytes = 32 * 1024 * 1024`;
   - `enum DiagramFormatError { Malformed, NotADiagram, NewerVersion, TooLarge }` and
     `DiagramFormatException(DiagramFormatError error, string message, Exception? inner)`;
   - `DiagramSerializer`: one static `JsonSerializerOptions` — camelCase names, `WriteIndented`,
     `NewLine = "\n"`, `JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues:
     false)`, `DefaultIgnoreCondition = WhenWritingNull`, `MaxDepth = 32`; `string
     Serialize(DiagramDocument)` (ends with one `\n`); `DiagramDocument Deserialize(string json)`:
     `JsonException` or a null result → `Malformed`; `Format` ≠ `FormatName` → `NotADiagram`;
     `Version` > `CurrentVersion` → `NewerVersion`; `Version` < 1 → `Malformed`; then
     `DiagramValidator.Normalize`;
   - `DiagramValidator.Normalize(DiagramDocument)` → the same instance when nothing needs changing.
     Rules, in order: drop shapes with a null/empty or already-seen `Id` (ids are unique across
     shapes and connectors); drop shapes with a non-finite `X`/`Y`/`Width`/`Height`/`Rotation`;
     clamp `Width`/`Height` to `[10, 100000]` and `X`/`Y` to `±1000000`; normalize `Rotation`;
     clamp `CornerRadius` to `[0, min(Width, Height) / 2]`; null `Text` → `""`; drop connectors with
     a null/duplicate `Id`, a null end, an end with neither a known `ShapeId` nor a finite `Point`,
     or both ends on the same shape; null labels → `""`;
   - `IDiagramStore`: `Task<DiagramDocument> LoadAsync(string path, CancellationToken
     cancellationToken = default)`, `Task SaveAsync(string path, DiagramDocument document,
     CancellationToken cancellationToken = default)`;
   - `DiagramFileStore(long maximumBytes = DiagramFileType.MaximumBytes) : IDiagramStore` — load: a
     longer file → `TooLarge`, else read UTF-8 and `Deserialize`; save: UTF-8 without BOM to
     `.{name}.{guid:N}.tmp` beside the target, `Flush(true)`, `File.Move(overwrite: true)`, the
     temporary file deleted on failure. `ConfigureAwait(false)` on every await.
4. `docs/file-format.md` — the format, version 1: root fields, every `Shape`/`GeometricShape`/
   `Connector`/`ConnectorEnd` property with its type and default, the enum spellings, the unit and
   rotation conventions, what the validator drops or clamps, and one complete example.
5. Core tests: `Geometry/Matrix2DTests` (rotation about a centre, product order, inverse),
   `Rect2DTests`; `Serialization/DiagramSerializerTests` (round trip is byte-stable:
   `Serialize(Deserialize(json)) == json` for a document using every `ShapeKind`, `ShapeColor`,
   `ConnectorKind` and both routings; the discriminator is `"shape"`; enums are camelCase strings;
   an unknown property is ignored; each `DiagramFormatError`), `DiagramValidatorTests` (one test per
   rule; a valid document comes back reference-equal), `DiagramFileStoreTests` (save then load; a
   file over the cap → `TooLarge`; saving over an existing file leaves no `.tmp` behind).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- The example in `docs/file-format.md` is loaded verbatim by a test and round-trips unchanged.
- `DiagramSerializer.Serialize(DiagramDocument.Empty)` contains `"format": "enigma-draw"` and
  `"version": 1`, uses LF only and ends with a newline.

## PHASE03 — Document tabs & file commands

**Status:** TODO
**Branch:** `feature/feature-0407-phase03-tabs-file-commands`

### Steps

1. Core `Editing/`:
   - `UndoHistory<T>(int capacity = 200)`: `Push(T previous)` (clears redo, drops the oldest past
     the capacity), `CanUndo`, `CanRedo`, `T Undo(T current)`, `T Redo(T current)`;
   - `DiagramEditor(DiagramDocument document, Func<string>? idFactory = null)`: `Document`,
     `Apply(Func<DiagramDocument, DiagramDocument> edit)` (no history entry when the result is
     reference-equal), `Undo()`, `Redo()`, `CanUndo`, `CanRedo`, `IsDirty`
     (`!ReferenceEquals(Document, saved)`), `MarkSaved()`, `string NewId()`,
     `event EventHandler? Changed` (raised after every document, history or saved-state change);
   - `DiagramSession(DiagramEditor editor)`: `Editor`. The per-document state bag later items add
     the viewport and the interaction controller to.
2. Core `Serialization/StartupFiles.cs` — ported from the sibling's `Documents/StartupFiles.cs`.
3. Desktop services:
   - `DiagramSessionFactory` (singleton): `DiagramSession Create(DiagramDocument document)`;
   - `IFilePrompts` / `FilePrompts`: `Task<IReadOnlyList<string>> AskDiagramsToOpenAsync()` (multi-
     select; filters "Enigma Draw diagram" `*.edraw`, then All files) and `Task<string?>
     AskWhereToSaveAsync(string suggestedName)` (`defaultExtension: "edraw"`, overwrite prompt);
   - `IUnsavedChangesPrompt`, `UnsavedChangesPrompt`, `UnsavedChangesChoice`, `IAppShutdown`,
     `AppShutdown`, `StatusMessages` — ported;
   - `IDocumentFiles` / `DocumentFiles` (needs `IDiagramStore`, `IMessageService`, `StatusMessages`,
     `ILogger<DocumentFiles>`): `Task<DiagramDocument?> TryLoadAsync(string path)` — a failure
     (`DiagramFormatException`, `IOException`, `UnauthorizedAccessException`) is logged, shown as
     "Could not open {file name}" with a reason worded per error, and returns `null`;
     `Task<bool> TrySaveAsync(string path, DiagramDocument document)` — a failure is logged, shown
     as "Could not save {file name}" and returns `false`; success posts "Saved {path}" to
     `StatusMessages`.
4. Desktop ViewModels:
   - `DocumentTabViewModel(DiagramSession session, string? filePath, int untitledNumber)`:
     `Session`, `string? FilePath` (settable), `Title` (file name, or `Untitled-{n}`), `ToolTip`
     (full path, or the title), `bool IsDirty` (follows `Session.Editor.Changed`), `string Summary`
     ("{n} shapes, {m} connectors");
   - `StatusBarViewModel`: `StatusMessages Messages`;
   - `WorkspaceViewModel` (singleton; needs `IDocumentFiles`, `DiagramSessionFactory`,
     `IFilePrompts`, `IUnsavedChangesPrompt`):
     `ObservableCollection<DocumentTabViewModel> Tabs`, `ActiveTab`, `HasActiveTab`;
     `NewCommand`, `OpenCommand`, `SaveCommand`, `SaveAsCommand`,
     `CloseTabCommand` / `CloseOtherTabsCommand` / `CloseAllTabsCommand`
     (`AsyncRelayCommand<DocumentTabViewModel?>`, null = the active tab), `NextTabCommand`,
     `PreviousTabCommand`; `Task OpenFilesAsync(IReadOnlyList<string> paths)`, `Task<bool>
     TryCloseAllAsync()`, `Task StartAsync(StartupFiles startup)`. Rules:
     - a path already open (ordinal on Linux, ordinal-ignore-case elsewhere) activates its tab;
     - a load that `IDocumentFiles` reports as failed opens no tab;
     - `StartAsync`: every existing file opens in order; a missing one is reported "File not found";
       with no tab at the end, one `Untitled-1` is created;
     - Save on an untitled tab is Save As; a cancelled picker changes nothing; a failed write leaves
       the tab dirty and its path unchanged;
     - a successful save calls `MarkSaved()` and, for Save As, sets the tab's `FilePath`;
     - closing a dirty tab asks Save / Don't save / Cancel; Save that fails or is cancelled keeps
       the tab; closing activates the neighbour to the right, else to the left;
     - untitled numbers count up for the lifetime of the window.
   - `MainWindowViewModel` gains `Workspace`, `StatusBar`, and `Title` becomes
     `"{tab title}{ •} — Enigma Draw"` (`•` when dirty; just "Enigma Draw" with no tab).
5. Views:
   - `Views/WorkspaceView.axaml` (`x:DataType="vm:WorkspaceViewModel"`): the tab strip ported from
     the sibling's `EditorPaneView.axaml` (`ListBox x:Name="Tabs"`, horizontal, dirty dot / close
     button sharing one slot, tab context menu with Close, Close Others, Close All; middle-click
     closes), over a placeholder area: `ActiveTab.Summary` centred, or "No diagram is open. Use
     File → New or File → Open…" without a tab;
   - `MainWindow.axaml`: *File* menu — New `Ctrl+N`, Open… `Ctrl+O`, Save `Ctrl+S`, Save As…
     `Ctrl+Shift+S`, Close Tab `Ctrl+W`, Exit; matching `Window.KeyBindings`, plus `Ctrl+Tab` /
     `Ctrl+Shift+Tab`; `WorkspaceView` in the content area; the status bar shows
     `StatusBar.Messages.Current`;
   - `MainWindow.axaml.cs`: `OnClosing` — unless already confirmed, when a tab is dirty cancel the
     close and run `Workspace.TryCloseAllAsync()`; on `true` mark confirmed and `Close()` again.
6. `App.axaml.cs`: after the window is assigned, post to the UI thread: parse `desktop.Args` with
   `StartupFiles.Parse` (on `Task.Run`, working directory `Environment.CurrentDirectory`), then
   `Workspace.StartAsync`; `.Forget(errorReporter)`.
7. Tests — Core: `UndoHistoryTests`, `DiagramEditorTests` (apply/undo/redo; undo back to the saved
   document is not dirty; a no-op edit adds no history; capacity), `StartupFilesTests` (ported).
   Desktop: fakes `FakeFilePrompts`, `FakeUnsavedChangesPrompt`; `DocumentFilesTests` (each failure
   kind is reported once and returns null/false); `WorkspaceViewModelTests` over a real
   `DocumentFiles` + `DiagramFileStore` in a `TempFolder` — one test per rule of step 4;
   `DocumentTabViewModelTests`; headless `WorkspaceViewTests` (a tab's title shows in the strip).

### Acceptance criteria

- Build with 0 warnings; all tests pass.
- `dotnet run --project src/Enigma.Draw.Desktop -- a.edraw b.edraw` opens both in tabs, in order;
  with no argument it starts on `Untitled-1`; a missing or invalid file raises a message and the
  app keeps running.
- New, Open, Save, Save As and Close Tab work from the menu and their shortcuts; saving writes a
  file `DiagramFileStore.LoadAsync` reads back.
- Closing a dirty tab, or the window with a dirty tab, asks Save / Don't save / Cancel, and Cancel
  keeps everything open.

## Out of scope

- Drawing anything: the canvas is `FEATURE-6AF2`.
- Installers and the registration of the `.edraw` association (a release item, through
  `dotnet-release`). The contract it must honour: extension `.edraw`, MIME type
  `application/x-enigma-draw`, the application launched with the file paths as plain arguments.
- Single-instance forwarding (a second launch opens a second window), session restore, autosave,
  crash recovery, recent files.
- The application icon (`Assets/app.ico`): the art is user-owned; wire it when it exists.
- Filling `README.md` and `RELEASENOTES.md` (the release does).

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Solution shape | Core + Desktop + two test projects, net10.0, CPM | The draft points at Enigma.TextEditor; five siblings share this shape | A single Desktop project — nothing testable without a UI |
| Mutable or immutable model | Immutable records, undo by document snapshots | Undo, dirty tracking and pure, testable edit functions come for free | Mutable objects + command pattern — every edit needs a hand-written inverse |
| File extension | `.edraw` | The draft asks for file association, which needs an extension of its own | `.json` (collides with every JSON file), `.draw.json` (double extensions associate badly) |
| Settings and logging stack | `Enigma.Configuration` + `Enigma.Logging.NLog`, as the sibling | A persisted theme needs settings; the sibling's code ports as is | Hand-rolled JSON settings; no log |
| Unhandled errors | Minimal reporter: log + InfoBar, app stays alive | The user can still save after a bug | Porting the sibling's 900-line safety net — out of proportion for a first version |
| Missing start-up file | Reported, not opened | An empty diagram bound to a mistyped path is a surprise | The sibling's "new buffer at that path" |
| Single instance | Not in this version | The draft only asks to handle the arguments | Porting the sibling's instance forwarding now |
| Zoom/pan in the file | Not saved | Stable files, cleaner diffs | A `view` block in the JSON |
