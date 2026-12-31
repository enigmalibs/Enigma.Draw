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
    /// <param name="export">Writes the files.</param>
    /// <param name="copy">Fills the clipboard.</param>
    /// <param name="active">The active document.</param>
    public ExportCommandsViewModel(IExportService export, ICopyService copy, ActiveSession active)
    {
        ArgumentNullException.ThrowIfNull(export);
        ArgumentNullException.ThrowIfNull(copy);
        _active = active ?? throw new ArgumentNullException(nameof(active));

        ExportDiagramSvgCommand = new AsyncRelayCommand(() => export.ExportSvgAsync(ExportScope.Diagram), () => _active.Current is not null);
        ExportSelectionSvgCommand = new AsyncRelayCommand(() => export.ExportSvgAsync(ExportScope.Selection), () => _active.Current?.Editor.Selection.Count > 0);
        CopyAsSvgCommand = new AsyncRelayCommand(copy.CopySvgAsync, () => _active.Current is not null);
        ExportDiagramPngCommand = new AsyncRelayCommand(() => export.ExportPngAsync(ExportScope.Diagram), () => _active.Current is not null);
        ExportSelectionPngCommand = new AsyncRelayCommand(() => export.ExportPngAsync(ExportScope.Selection), () => _active.Current?.Editor.Selection.Count > 0);
        CopyAsPngCommand = new AsyncRelayCommand(copy.CopyPngAsync, () => _active.Current is not null);

        AsyncRelayCommand[] all = [ExportDiagramSvgCommand, ExportSelectionSvgCommand, CopyAsSvgCommand, ExportDiagramPngCommand, ExportSelectionPngCommand, CopyAsPngCommand];
        _active.StateChanged += (_, _) =>
        {
            foreach (AsyncRelayCommand command in all)
            {
                command.NotifyCanExecuteChanged();
            }
        };
    }

    /// <summary>Gets <em>Export → Diagram as SVG…</em>.</summary>
    public AsyncRelayCommand ExportDiagramSvgCommand { get; }

    /// <summary>Gets <em>Export → Selection as SVG…</em>, enabled with a selection.</summary>
    public AsyncRelayCommand ExportSelectionSvgCommand { get; }

    /// <summary>Gets <em>Copy as SVG</em>: the selection, or the whole diagram when nothing is selected.</summary>
    public AsyncRelayCommand CopyAsSvgCommand { get; }

    /// <summary>Gets <em>Export → Diagram as PNG…</em>.</summary>
    public AsyncRelayCommand ExportDiagramPngCommand { get; }

    /// <summary>Gets <em>Export → Selection as PNG…</em>, enabled with a selection.</summary>
    public AsyncRelayCommand ExportSelectionPngCommand { get; }

    /// <summary>Gets <em>Copy as PNG</em> (<c>Ctrl+Shift+C</c>): the selection, or the whole diagram when nothing is selected.</summary>
    public AsyncRelayCommand CopyAsPngCommand { get; }
}
