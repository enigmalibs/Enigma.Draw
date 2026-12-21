using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// The UML commands of the shape menu: each opens the inline editor on a new row of the single
/// selected classifier.
/// </summary>
public sealed class UmlCommandsViewModel : ObservableObject
{
    private readonly ActiveSession _active;

    /// <summary>
    /// Initializes a new instance of the <see cref="UmlCommandsViewModel"/> class.
    /// </summary>
    /// <param name="active">The active document.</param>
    public UmlCommandsViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        AddAttributeCommand = new RelayCommand(() => RequestNewRow(TextEditPart.UmlAttribute), () => CanAddMembers);
        AddOperationCommand = new RelayCommand(() => RequestNewRow(TextEditPart.UmlOperation), () => CanAddMembers);
        AddLiteralCommand = new RelayCommand(() => RequestNewRow(TextEditPart.UmlLiteral), () => IsEnumerationSelected);

        _active.CurrentChanged += (_, _) => Refresh();
        _active.StateChanged += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>Gets a value indicating whether exactly one classifier, and nothing else, is selected.</summary>
    public bool IsClassifierSelected { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether that classifier is an enumeration, which takes literals.</summary>
    public bool IsEnumerationSelected { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether that classifier takes attributes and operations: it is not an enumeration.</summary>
    public bool CanAddMembers { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets <em>Add Attribute</em>.</summary>
    public RelayCommand AddAttributeCommand { get; }

    /// <summary>Gets <em>Add Operation</em>.</summary>
    public RelayCommand AddOperationCommand { get; }

    /// <summary>Gets <em>Add Literal</em>.</summary>
    public RelayCommand AddLiteralCommand { get; }

    private void RequestNewRow(TextEditPart part) => _active.Current?.Interaction.RequestNewRow(part);

    private void Refresh()
    {
        UmlClassifierShape? classifier = _active.Current?.Editor is { Selection.Count: 1 } editor && editor.SelectedShapes is [UmlClassifierShape shape] ? shape : null;

        IsClassifierSelected = classifier is not null;
        IsEnumerationSelected = classifier?.Kind == UmlClassifierKind.Enumeration;
        CanAddMembers = IsClassifierSelected && !IsEnumerationSelected;
        AddAttributeCommand.NotifyCanExecuteChanged();
        AddOperationCommand.NotifyCanExecuteChanged();
        AddLiteralCommand.NotifyCanExecuteChanged();
    }
}
