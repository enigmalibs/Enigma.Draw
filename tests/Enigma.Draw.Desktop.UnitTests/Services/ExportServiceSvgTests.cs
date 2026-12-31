using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Xml.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class ExportServiceSvgTests : IDisposable
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private readonly TempFolder _folder = new();
    private readonly ActiveSession _active = new();
    private readonly FakeFilePrompts _prompts = new();
    private readonly FakeClipboardService _clipboard = new();
    private readonly FakeMessageService _messages = new();
    private readonly RecordingLogger<FileFailures> _logger = new();
    private readonly StatusMessages _status = new();
    private readonly FakeThemeService _theme = new();
    private readonly TempFolder _settingsFolder = new();
    private readonly ExportService _export;
    private readonly CopyService _copy;
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a", Text = "Alpha" }, new GeometricShape { Id = "b", X = 400, Text = "Beta" }],
        }),
        ApproximateTextMeasurer.Instance);

    public ExportServiceSvgTests()
    {
        ExportRenderer renderer = new(_active, _theme, SettingsLoader.Load(_settingsFolder.PathOf(AppPaths.SettingsFileName)).Config, new PngRenderer());
        _export = new ExportService(renderer, _prompts, new FileFailures(_messages, new FailureText("/logs/app.log"), _logger), _status);
        _copy = new CopyService(renderer, _clipboard, _status);
        _active.TitleSource = () => "plan.edraw";
        _active.Current = _session;
    }

    public void Dispose()
    {
        _folder.Dispose();
        _settingsFolder.Dispose();
    }

    private static string[] Texts(string svg) => [.. XDocument.Parse(svg).Descendants(Svg + "text").Select(text => text.Value)];

    [Fact]
    public async Task TheDiagram_IsWrittenWhereTheUserSays()
    {
        string path = _folder.PathOf("plan.svg");
        _prompts.ExportPaths.Enqueue(path);

        await _export.ExportSvgAsync(ExportScope.Diagram);

        Assert.Equal(("plan", ".svg", "SVG image"), _prompts.LastExport);
        byte[] bytes = File.ReadAllBytes(path);
        Assert.NotEqual(0xEF, bytes[0]);
        Assert.Equal(["Alpha", "Beta"], Texts(File.ReadAllText(path)));
        Assert.Equal($"Exported {path}", _status.Current);
    }

    [Fact]
    public async Task TheExport_IsInTheApplicationsTheme()
    {
        _theme.IsDark = true;

        await _copy.CopySvgAsync();

        Assert.Contains($"fill=\"{DiagramTheme.Dark.CanvasBackground.ToRgbHex()}\"", _clipboard.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TheSelection_IsAllThatIsWritten()
    {
        string path = _folder.PathOf("part.svg");
        _prompts.ExportPaths.Enqueue(path);
        _session.Editor.Select(["b"]);

        await _export.ExportSvgAsync(ExportScope.Selection);

        Assert.Equal(["Beta"], Texts(File.ReadAllText(path)));
    }

    [Fact]
    public async Task ACancelledPicker_WritesNothing()
    {
        await _export.ExportSvgAsync(ExportScope.Diagram);

        Assert.Empty(Directory.GetFiles(_folder.Root));
        Assert.Null(_status.Current);
    }

    [Fact]
    public async Task AFolderThatCannotBeWritten_IsReported()
    {
        _prompts.ExportPaths.Enqueue(Path.Combine(_folder.Root, "missing", "plan.svg"));

        await _export.ExportSvgAsync(ExportScope.Diagram);

        Assert.Equal("Could not export plan.svg", Assert.Single(_messages.Errors).Title);
        (LogLevel level, string message, Exception? exception) = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Warning, level);
        Assert.StartsWith("Could not export ", message, StringComparison.Ordinal);
        Assert.IsType<DirectoryNotFoundException>(exception);
    }

    [Fact]
    public async Task AnEmptyDiagram_HasNothingToExport()
    {
        _active.Current = new DiagramSession(new DiagramEditor(DiagramDocument.Empty), ApproximateTextMeasurer.Instance);

        await _export.ExportSvgAsync(ExportScope.Diagram);
        await _copy.CopySvgAsync();

        Assert.Null(_prompts.LastExport);
        Assert.Empty(_clipboard.Texts);
        Assert.Equal(ExportRenderer.NothingToExport, _status.Current);
    }

    [Fact]
    public async Task Copy_PutsTheSelectionOrTheDiagramOnTheClipboard()
    {
        await _copy.CopySvgAsync();
        Assert.Equal(["Alpha", "Beta"], Texts(_clipboard.Text!));
        Assert.Equal("Copied as SVG", _status.Current);

        _session.Editor.Select(["a"]);
        await _copy.CopySvgAsync();
        Assert.Equal(["Alpha"], Texts(_clipboard.Text!));
    }

    [Fact]
    public async Task AClipboardThatFails_IsSaid()
    {
        _clipboard.Throws = new ExternalException("busy");

        await _copy.CopySvgAsync();

        Assert.Equal("The clipboard is not available", _status.Current);
    }

    [Fact]
    public async Task TextBeingTyped_IsPartOfTheExportAndOfTheCopy()
    {
        int step = 0;
        _active.PendingInputCommitter = () => _session.Editor.SetText("a", $"Typed {++step}");
        string path = _folder.PathOf("plan.svg");
        _prompts.ExportPaths.Enqueue(path);

        await _export.ExportSvgAsync(ExportScope.Diagram);
        Assert.Contains("Typed 1", Texts(File.ReadAllText(path)));

        await _copy.CopySvgAsync();
        Assert.Equal(2, step);
    }

    // Written beside the old file and moved over it: whoever has the old one open still reads all of it.
    [Fact]
    public async Task AnExistingFile_IsReplaced_NotOverwrittenInPlace()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows does not replace a file that is open.");
        string path = _folder.PathOf("plan.svg");
        await File.WriteAllTextAsync(path, "the previous export", TestContext.Current.CancellationToken);
        _prompts.ExportPaths.Enqueue(path);

        using StreamReader previous = new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
        await _export.ExportSvgAsync(ExportScope.Diagram);

        Assert.Equal("the previous export", await previous.ReadToEndAsync(TestContext.Current.CancellationToken));
        Assert.Equal(["Alpha", "Beta"], Texts(File.ReadAllText(path)));
        Assert.Single(Directory.GetFiles(_folder.Root));
    }
}
