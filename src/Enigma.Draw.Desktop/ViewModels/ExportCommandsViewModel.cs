using System;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The export commands of the File and Edit menus and of the canvas menus.
/// </summary>
public sealed class ExportCommandsViewModel
{
    private readonly ActiveSession _active;

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportCommandsViewModel"/> class.
    /// </summary>
    /// <param name="export">Does the exporting.</param>
    /// <param name="active">The active document.</param>
    public ExportCommandsViewModel(IExportService export, ActiveSession active)
    {
        ArgumentNullException.ThrowIfNull(export);
        _active = active ?? throw new ArgumentNullException(nameof(active));

        ExportDiagramSvgCommand = new AsyncRelayCommand(() => export.ExportSvgAsync(ExportScope.Diagram), () => _active.Current is not null);
        ExportSelectionSvgCommand = new AsyncRelayCommand(() => export.ExportSvgAsync(ExportScope.Selection), () => _active.Current?.Editor.Selection.Count > 0);
        CopyAsSvgCommand = new AsyncRelayCommand(export.CopySvgAsync, () => _active.Current is not null);

        _active.StateChanged += (_, _) =>
        {
            ExportDiagramSvgCommand.NotifyCanExecuteChanged();
            ExportSelectionSvgCommand.NotifyCanExecuteChanged();
            CopyAsSvgCommand.NotifyCanExecuteChanged();
        };
    }

    /// <summary>Gets <em>Export → Diagram as SVG…</em>.</summary>
    public AsyncRelayCommand ExportDiagramSvgCommand { get; }

    /// <summary>Gets <em>Export → Selection as SVG…</em>, enabled with a selection.</summary>
    public AsyncRelayCommand ExportSelectionSvgCommand { get; }

    /// <summary>Gets <em>Copy as SVG</em>: the selection, or the whole diagram when nothing is selected.</summary>
    public AsyncRelayCommand CopyAsSvgCommand { get; }
}
