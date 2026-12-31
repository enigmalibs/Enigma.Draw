using System.Collections.Generic;
using System.Threading.Tasks;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class ExportCommandsViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly RecordingExport _export = new();
    private readonly ExportCommandsViewModel _commands;

    public ExportCommandsViewModelTests() => _commands = new ExportCommandsViewModel(_export, _export, _active);

    [Fact]
    public async Task TheCommands_FollowTheSessionAndTheSelection()
    {
        Assert.False(_commands.ExportDiagramSvgCommand.CanExecute(null));
        Assert.False(_commands.CopyAsSvgCommand.CanExecute(null));

        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty with { Shapes = [new GeometricShape { Id = "a" }] }), ApproximateTextMeasurer.Instance);
        _active.Current = session;

        Assert.True(_commands.ExportDiagramSvgCommand.CanExecute(null));
        Assert.True(_commands.CopyAsSvgCommand.CanExecute(null));
        Assert.False(_commands.ExportSelectionSvgCommand.CanExecute(null));
        Assert.False(_commands.ExportSelectionPngCommand.CanExecute(null));

        session.Editor.Select(["a"]);
        Assert.True(_commands.ExportSelectionSvgCommand.CanExecute(null));
        Assert.True(_commands.ExportSelectionPngCommand.CanExecute(null));

        await _commands.ExportDiagramSvgCommand.ExecuteAsync(null);
        await _commands.ExportSelectionSvgCommand.ExecuteAsync(null);
        await _commands.CopyAsSvgCommand.ExecuteAsync(null);
        await _commands.ExportDiagramPngCommand.ExecuteAsync(null);
        await _commands.ExportSelectionPngCommand.ExecuteAsync(null);
        await _commands.CopyAsPngCommand.ExecuteAsync(null);

        Assert.Equal(["svg Diagram", "svg Selection", "copy svg", "png Diagram", "png Selection", "copy png"], _export.Calls);
    }

    private sealed class RecordingExport : IExportService, ICopyService
    {
        public List<string> Calls { get; } = [];

        public Task ExportSvgAsync(ExportScope scope)
        {
            Calls.Add($"svg {scope}");
            return Task.CompletedTask;
        }

        public Task CopySvgAsync()
        {
            Calls.Add("copy svg");
            return Task.CompletedTask;
        }

        public Task ExportPngAsync(ExportScope scope)
        {
            Calls.Add($"png {scope}");
            return Task.CompletedTask;
        }

        public Task CopyPngAsync()
        {
            Calls.Add("copy png");
            return Task.CompletedTask;
        }
    }
}
