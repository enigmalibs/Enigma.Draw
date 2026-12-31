using System;
using System.IO;
using Avalonia.Media.Imaging;
using Enigma.Configuration;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Export;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

[Collection(HeadlessCollection.Name)]
public sealed class ExportServicePngTests(HeadlessAvaloniaFixture fixture) : IDisposable
{
    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private readonly TempFolder _folder = new();
    private readonly FakeFilePrompts _prompts = new();
    private readonly FakeClipboardService _clipboard = new();
    private readonly FakeThemeService _theme = new();
    private readonly StatusMessages _status = new();

    public void Dispose() => _folder.Dispose();

    // One 100 × 50 red box: its export area is 132 × 82.
    private (ExportService Export, CopyService Copy, IConfig<AppSettings> Settings, DiagramSession Session) Create(double boxWidth = 100)
    {
        ActiveSession active = new();
        IConfig<AppSettings> settings = SettingsLoader.Load(_folder.PathOf(AppPaths.SettingsFileName)).Config;
        AvaloniaTextMeasurer measurer = new();
        DiagramSession session = new(
            new DiagramEditor(DiagramDocument.Empty with
            {
                Shapes = [new GeometricShape { Id = "a", Width = boxWidth, Height = 50, Color = ShapeColor.Red }, new GeometricShape { Id = "b", Y = 200 }],
            }),
            measurer);
        active.TitleSource = () => "plan.edraw";
        active.Current = session;

        ExportRenderer renderer = new(active, _theme, settings, new PngRenderer());

        return (new ExportService(renderer, _prompts, new FileFailures(new FakeMessageService(), new FailureText("/logs/app.log"), NullLogger<FileFailures>.Instance), _status), new CopyService(renderer, _clipboard, _status), settings, session);
    }

    [Fact]
    public void ThePng_IsWritten_AtTheScaleOfTheSettings()
        => fixture.RunAsync(async () =>
        {
            (ExportService export, _, IConfig<AppSettings> settings, DiagramSession session) = Create();
            settings.Value.ExportScale = 3;
            session.Editor.Select(["a"]);
            string path = _folder.PathOf("plan.png");
            _prompts.ExportPaths.Enqueue(path);

            await export.ExportPngAsync(ExportScope.Selection);

            Assert.Equal(("plan", ".png", "PNG image"), _prompts.LastExport);
            Assert.Equal(PngSignature, File.ReadAllBytes(path)[..8]);
            using Bitmap saved = new(path);
            Assert.Equal((132 * 3, 82 * 3), (saved.PixelSize.Width, saved.PixelSize.Height));
            Assert.Equal($"Exported {path}", _status.Current);
        });

    [Fact]
    public void ACancelledPicker_WritesNothing()
        => fixture.RunAsync(async () =>
        {
            (ExportService export, _, _, _) = Create();

            await export.ExportPngAsync(ExportScope.Diagram);

            Assert.Empty(Directory.GetFiles(_folder.Root, "*.png"));
        });

    [Fact]
    public void ATooLargeDiagram_IsExportedSmaller_AndSaysSo()
        => fixture.RunAsync(async () =>
        {
            (ExportService export, _, _, DiagramSession session) = Create(boxWidth: 10_000);
            session.Editor.Select(["a"]);
            _prompts.ExportPaths.Enqueue(_folder.PathOf("wide.png"));

            await export.ExportPngAsync(ExportScope.Selection);

            Assert.Equal("Exported at 1.63× — the diagram is too large for 2×", _status.Current);
        });

    [Fact]
    public void Copy_HandsTheClipboardAnImage_InTheSettingsThemeAndBackground()
        => fixture.RunAsync(async () =>
        {
            (_, CopyService copy, IConfig<AppSettings> settings, DiagramSession session) = Create();
            session.Editor.Select(["a"]);

            settings.Value.ExportTheme = ExportTheme.Dark;
            await copy.CopyPngAsync();

            using (BitmapPixels pixels = new(_clipboard.Bitmaps[0]))
            {
                Assert.Equal((264, 164), (pixels.Size.Width, pixels.Size.Height));
                Assert.Equal(BitmapPixels.Argb(DiagramTheme.Dark.CanvasBackground), pixels.At(2, 2));
            }

            Assert.Equal("Copied as PNG", _status.Current);

            settings.Value.ExportBackground = ExportBackground.Transparent;
            settings.Value.ExportTheme = ExportTheme.SameAsApp;
            _theme.IsDark = false;
            await copy.CopyPngAsync();

            using BitmapPixels transparent = new(_clipboard.Bitmaps[1]);
            Assert.Equal(0u, transparent.At(2, 2) >> 24);
            Assert.Equal(BitmapPixels.Argb(DiagramTheme.Light.Resolve(ShapeColor.Red).Fill), transparent.At(132, 82));
        });

    [Fact]
    public void TheSvg_FollowsTheSettingsToo()
        => fixture.RunAsync(async () =>
        {
            (_, CopyService copy, IConfig<AppSettings> settings, _) = Create();
            settings.Value.ExportBackground = ExportBackground.Transparent;

            await copy.CopySvgAsync();
            Assert.DoesNotContain("<rect", _clipboard.Text, StringComparison.Ordinal);

            settings.Value.ExportBackground = ExportBackground.Solid;
            settings.Value.ExportTheme = ExportTheme.Dark;
            await copy.CopySvgAsync();
            Assert.Contains(DiagramTheme.Dark.CanvasBackground.ToRgbHex(), _clipboard.Text, StringComparison.Ordinal);
        });

    [Fact]
    public void AnExistingFile_IsReplaced_NotOverwrittenInPlace()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows does not replace a file that is open.");

        fixture.RunAsync(async () =>
        {
            (ExportService export, _, _, _) = Create();
            string path = _folder.PathOf("plan.png");
            File.WriteAllText(path, "the previous export");
            _prompts.ExportPaths.Enqueue(path);

            using StreamReader previous = new(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
            await export.ExportPngAsync(ExportScope.Diagram);

            Assert.Equal("the previous export", previous.ReadToEnd());
            Assert.Equal(PngSignature, File.ReadAllBytes(path)[..8]);
        });
    }

    [Fact]
    public void ADiagramAsWideAsAllowed_IsExported()
        => fixture.RunAsync(async () =>
        {
            (ExportService export, _, _, DiagramSession session) = Create();
            session.Editor.UpdateShape("a", shape => shape with { X = -DiagramValidator.MaxCoordinate });
            session.Editor.UpdateShape("b", shape => shape with { X = DiagramValidator.MaxCoordinate });
            string path = _folder.PathOf("widest.png");
            _prompts.ExportPaths.Enqueue(path);

            await export.ExportPngAsync(ExportScope.Diagram);

            using Bitmap saved = new(path);
            Assert.InRange(saved.PixelSize.Width, 16_000, PngSizing.MaxSide);
            Assert.Equal("Exported at 0.0081× — the diagram is too large for 2×", _status.Current);
        });
}
