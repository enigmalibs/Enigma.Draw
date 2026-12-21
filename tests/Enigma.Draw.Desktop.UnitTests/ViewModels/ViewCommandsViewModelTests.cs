using System.Threading.Tasks;
using Enigma.Configuration;
using Enigma.Draw.Core;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class ViewCommandsViewModelTests : System.IDisposable
{
    private readonly TempFolder _folder = new();
    private readonly ActiveSession _active = new();
    private readonly FakeSettingsWriter _writer = new();
    private readonly IConfig<AppSettings> _settings;
    private readonly ViewCommandsViewModel _view;

    public ViewCommandsViewModelTests()
    {
        _settings = SettingsLoader.Load(_folder.PathOf(AppPaths.SettingsFileName)).Config;
        _view = new ViewCommandsViewModel(_active, _settings, _writer);
    }

    public void Dispose() => _folder.Dispose();

    private DiagramSession Open(DiagramDocument? document = null)
    {
        DiagramSession session = new(new DiagramEditor(document ?? DiagramDocument.Empty), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);
        _active.Current = session;

        return session;
    }

    [Fact]
    public void WithoutASession_TheViewCommandsAreDisabled()
    {
        Assert.False(_view.ZoomInCommand.CanExecute(null));
        Assert.False(_view.ZoomToFitCommand.CanExecute(null));
        Assert.False(_view.GoToOriginCommand.CanExecute(null));

        Open();

        Assert.True(_view.ZoomInCommand.CanExecute(null));
        Assert.True(_view.GoToOriginCommand.CanExecute(null));
    }

    [Fact]
    public void ZoomInOutAndReset_ActOnTheActiveViewport()
    {
        DiagramSession session = Open();

        _view.ZoomInCommand.Execute(null);
        Assert.Equal(1.25, session.Viewport.Zoom);

        _view.ZoomOutCommand.Execute(null);
        _view.ZoomOutCommand.Execute(null);
        Assert.Equal(0.8, session.Viewport.Zoom, 9);

        _view.ResetZoomCommand.Execute(null);
        Assert.Equal(1, session.Viewport.Zoom);
    }

    [Fact]
    public void GoToOrigin_PutsTheOriginTopLeft()
    {
        DiagramSession session = Open();
        session.Viewport.PanBy(-300, -200);

        _view.GoToOriginCommand.Execute(null);

        Assert.Equal(default, session.Viewport.Pan);
    }

    [Fact]
    public void ZoomToFit_ShowsEveryShape()
    {
        DiagramSession session = Open(DiagramDocument.Empty with
        {
            Shapes = [new GeometricShape { Id = "a", X = 2000, Y = 1000, Width = 1440, Height = 100 }],
        });

        _view.ZoomToFitCommand.Execute(null);

        Assert.Equal(0.5, session.Viewport.Zoom, 9);
        Assert.True(session.Viewport.VisibleWorld.Contains(new Point2D(2000, 1000)));
        Assert.True(session.Viewport.VisibleWorld.Contains(new Point2D(3440, 1100)));
    }

    [Fact]
    public async Task TheGridToggle_FlipsTheSetting_AndSavesIt()
    {
        Assert.True(_view.ShowGrid);

        await _view.ToggleGridCommand.ExecuteAsync(null);

        Assert.False(_view.ShowGrid);
        Assert.False(_settings.Value.ShowGrid);
        Assert.Equal(1, _writer.Saves);
    }

    [Fact]
    public void EachTab_KeepsItsOwnViewport()
    {
        DiagramSession first = Open();
        _view.ZoomInCommand.Execute(null);
        DiagramSession second = Open();

        _view.ZoomOutCommand.Execute(null);

        Assert.Equal(1.25, first.Viewport.Zoom);
        Assert.Equal(0.8, second.Viewport.Zoom, 9);
    }

    [Fact]
    public void ThePanelWidths_ComeFromTheSettings_ClampedToTheirRanges()
    {
        Assert.Equal((AppSettings.DefaultPaletteWidth, AppSettings.DefaultInspectorWidth), (_view.PaletteWidth, _view.InspectorWidth));

        _settings.Value.PaletteWidth = 5000;
        _settings.Value.InspectorWidth = double.NaN;

        Assert.Equal(AppSettings.MaxPaletteWidth, _view.PaletteWidth);
        Assert.Equal(AppSettings.DefaultInspectorWidth, _view.InspectorWidth);
    }

    [Fact]
    public void SettingAWidth_ClampsAndNotifies_WithoutSaving()
    {
        int notified = 0;
        _view.PropertyChanged += (_, e) => notified += e.PropertyName is nameof(ViewCommandsViewModel.PaletteWidth) or nameof(ViewCommandsViewModel.InspectorWidth) ? 1 : 0;

        _view.PaletteWidth = 300.4;
        _view.InspectorWidth = 10;
        _view.PaletteWidth = 300;

        Assert.Equal((300d, AppSettings.MinInspectorWidth), (_settings.Value.PaletteWidth, _settings.Value.InspectorWidth));
        Assert.Equal(2, notified);
        Assert.Equal(0, _writer.Saves);
    }

    [Fact]
    public async Task SavingThePanelWidths_WritesTheSettingsOnce()
    {
        _view.PaletteWidth = 320;

        await _view.SavePanelWidthsCommand.ExecuteAsync(null);

        Assert.Equal(1, _writer.Saves);
    }
}
