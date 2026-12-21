using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// One visibility of a member, as the inspector offers it.
/// </summary>
/// <param name="Value">The visibility.</param>
/// <param name="Symbol">Its symbol, as the diagram draws it; empty for none.</param>
/// <param name="Name">What it is called, for a tooltip and a screen reader.</param>
public sealed record UmlVisibilityChoice(UmlVisibility Value, string Symbol, string Name)
{
    /// <summary>
    /// Gets the choices, in the order of the notation: public, private, protected, package, none.
    /// </summary>
    public static IReadOnlyList<UmlVisibilityChoice> All { get; } =
    [
        Of(UmlVisibility.Public, "Public"),
        Of(UmlVisibility.Private, "Private"),
        Of(UmlVisibility.Protected, "Protected"),
        Of(UmlVisibility.Package, "Package"),
        Of(UmlVisibility.None, "No visibility"),
    ];

    /// <summary>
    /// The choice of a visibility.
    /// </summary>
    /// <param name="visibility">The visibility.</param>
    /// <returns>Its choice.</returns>
    public static UmlVisibilityChoice For(UmlVisibility visibility) => All.First(choice => choice.Value == visibility);

    private static UmlVisibilityChoice Of(UmlVisibility visibility, string name) => new(visibility, UmlMemberText.Symbol(visibility), name);
}

/// <summary>
/// One attribute or operation of the classifier the inspector shows.
/// </summary>
public sealed class UmlMemberRowViewModel : ObservableObject
{
    private readonly UmlInspectorViewModel _owner;
    private bool _refreshing;

    internal UmlMemberRowViewModel(UmlInspectorViewModel owner, bool isOperation, int index, int count)
    {
        _owner = owner;
        IsOperation = isOperation;
        Index = index;
        MoveUpCommand = new RelayCommand(() => _owner.MoveMember(IsOperation, Index, -1), () => Index > 0);
        MoveDownCommand = new RelayCommand(() => _owner.MoveMember(IsOperation, Index, +1), () => Index < count - 1);
        RemoveCommand = new RelayCommand(() => _owner.RemoveMember(IsOperation, Index));
    }

    /// <summary>Gets a value indicating whether the row is an operation rather than an attribute.</summary>
    public bool IsOperation { get; }

    /// <summary>Gets the row's place in its list.</summary>
    public int Index { get; }

    /// <summary>Gets the visibilities offered.</summary>
    public IReadOnlyList<UmlVisibilityChoice> Visibilities => UmlVisibilityChoice.All;

    /// <summary>Gets or sets the member's visibility.</summary>
    public UmlVisibilityChoice Visibility
    {
        get;
        set => Set(value, (member, choice) => choice is null ? member : member with { Visibility = choice.Value }, ref field);
    } = UmlVisibilityChoice.For(UmlVisibility.None);

    /// <summary>
    /// Gets or sets the signature. A signature that gains or loses its parameter list moves the member
    /// to the other list; an empty one is refused.
    /// </summary>
    public string Signature
    {
        get;
        set => Set(value, (member, text) => string.IsNullOrWhiteSpace(text) ? member : member with { Signature = text.Trim() }, ref field);
    } = string.Empty;

    /// <summary>Gets or sets a value indicating whether the member is static (drawn underlined).</summary>
    public bool IsStatic
    {
        get;
        set => Set(value, (member, flag) => member with { IsStatic = flag }, ref field);
    }

    /// <summary>Gets or sets a value indicating whether the member is abstract (drawn in italics).</summary>
    public bool IsAbstract
    {
        get;
        set => Set(value, (member, flag) => member with { IsAbstract = flag }, ref field);
    }

    /// <summary>Gets the command that moves the member one place up.</summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command that moves the member one place down.</summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>Gets the command that removes the member.</summary>
    public RelayCommand RemoveCommand { get; }

    internal void Load(UmlMember member)
    {
        _refreshing = true;

        try
        {
            Visibility = UmlVisibilityChoice.For(member.Visibility);
            Signature = member.Signature;
            IsStatic = member.IsStatic;
            IsAbstract = member.IsAbstract;
        }
        finally
        {
            _refreshing = false;
        }
    }

    private void Set<T>(T value, Func<UmlMember, T, UmlMember> update, ref T field, [System.Runtime.CompilerServices.CallerMemberName] string? name = null)
    {
        if (_refreshing)
        {
            SetProperty(ref field, value, name);
            return;
        }

        _owner.UpdateMember(IsOperation, Index, member => update(member, value));

        // A refused value snaps back: the owner reloaded the row, or rebuilt the list.
        OnPropertyChanged(name);
    }
}

/// <summary>
/// One literal of the enumeration the inspector shows.
/// </summary>
public sealed class UmlLiteralRowViewModel : ObservableObject
{
    private readonly UmlInspectorViewModel _owner;
    private bool _refreshing;

    internal UmlLiteralRowViewModel(UmlInspectorViewModel owner, int index, int count)
    {
        _owner = owner;
        Index = index;
        MoveUpCommand = new RelayCommand(() => _owner.MoveLiteral(Index, -1), () => Index > 0);
        MoveDownCommand = new RelayCommand(() => _owner.MoveLiteral(Index, +1), () => Index < count - 1);
        RemoveCommand = new RelayCommand(() => _owner.RemoveLiteral(Index));
    }

    /// <summary>Gets the row's place in the list.</summary>
    public int Index { get; }

    /// <summary>Gets or sets the literal; an empty one is refused.</summary>
    public string Text
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (!string.IsNullOrWhiteSpace(value))
            {
                _owner.SetLiteral(Index, value.Trim());
            }

            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets the command that moves the literal one place up.</summary>
    public RelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command that moves the literal one place down.</summary>
    public RelayCommand MoveDownCommand { get; }

    /// <summary>Gets the command that removes the literal.</summary>
    public RelayCommand RemoveCommand { get; }

    internal void Load(string literal)
    {
        _refreshing = true;

        try
        {
            Text = literal;
        }
        finally
        {
            _refreshing = false;
        }
    }
}

/// <summary>
/// The inspector's UML section: the kind, name and members of the single selected classifier. Every
/// change is one undo step, through <see cref="DiagramEditor.UpdateClassifier"/>.
/// </summary>
public sealed class UmlInspectorViewModel : ObservableObject
{
    /// <summary>The attribute <see cref="AddAttributeCommand"/> appends.</summary>
    public const string NewAttribute = "- name: Type";

    /// <summary>The operation <see cref="AddOperationCommand"/> appends.</summary>
    public const string NewOperation = "+ Operation(): void";

    /// <summary>The literal <see cref="AddLiteralCommand"/> appends.</summary>
    public const string NewLiteral = "LITERAL";

    private readonly ActiveSession _active;
    private bool _refreshing;
    private string? _shownId;

    /// <summary>
    /// Initializes a new instance of the <see cref="UmlInspectorViewModel"/> class.
    /// </summary>
    /// <param name="active">The active tab's session.</param>
    public UmlInspectorViewModel(ActiveSession active)
    {
        _active = active ?? throw new ArgumentNullException(nameof(active));
        AddAttributeCommand = new RelayCommand(() => Update(shape => shape with { Attributes = shape.Attributes.Add(UmlMemberText.Parse(NewAttribute)) }));
        AddOperationCommand = new RelayCommand(() => Update(shape => shape with { Operations = shape.Operations.Add(UmlMemberText.Parse(NewOperation)) }));
        AddLiteralCommand = new RelayCommand(() => Update(shape => shape with { Literals = shape.Literals.Add(NewLiteral) }));

        _active.CurrentChanged += (_, _) => Refresh();
        _active.StateChanged += (_, _) => Refresh();
        Refresh();
    }

    /// <summary>Gets a value indicating whether exactly one classifier, and nothing else, is selected.</summary>
    public bool IsVisible { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets the kinds a classifier can take.</summary>
    public IReadOnlyList<UmlClassifierKind> Kinds { get; } = Enum.GetValues<UmlClassifierKind>();

    /// <summary>
    /// Gets or sets the classifier's kind. Leaving <see cref="UmlClassifierKind.Class"/> clears
    /// <see cref="IsAbstract"/>; the members are kept, even when an enumeration does not show them.
    /// </summary>
    public UmlClassifierKind Kind
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            Update(shape => shape with { Kind = value, IsAbstract = value == UmlClassifierKind.Class && shape.IsAbstract });
            OnPropertyChanged();
        }
    }

    /// <summary>Gets or sets a value indicating whether the class is abstract (its name drawn in italics).</summary>
    public bool IsAbstract
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            Update(shape => shape.Kind == UmlClassifierKind.Class ? shape with { IsAbstract = value } : shape);
            OnPropertyChanged();
        }
    }

    /// <summary>Gets a value indicating whether the classifier is a class, which alone can be abstract.</summary>
    public bool CanBeAbstract { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether the classifier is an enumeration: it shows literals, not members.</summary>
    public bool IsEnumeration { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets a value indicating whether the classifier shows attributes and operations.</summary>
    public bool HasMembers { get; private set => SetProperty(ref field, value); }

    /// <summary>Gets or sets the classifier's name; an empty one is refused.</summary>
    public string Name
    {
        get;
        set
        {
            if (_refreshing)
            {
                SetProperty(ref field, value);
                return;
            }

            if (!string.IsNullOrWhiteSpace(value))
            {
                Update(shape => shape with { Name = value.Trim() });
            }

            OnPropertyChanged();
        }
    } = string.Empty;

    /// <summary>Gets the attributes, in order.</summary>
    public ObservableCollection<UmlMemberRowViewModel> Attributes { get; } = [];

    /// <summary>Gets the operations, in order.</summary>
    public ObservableCollection<UmlMemberRowViewModel> Operations { get; } = [];

    /// <summary>Gets the enumeration's literals, in order.</summary>
    public ObservableCollection<UmlLiteralRowViewModel> Literals { get; } = [];

    /// <summary>Gets the command that appends an attribute, <see cref="NewAttribute"/>.</summary>
    public RelayCommand AddAttributeCommand { get; }

    /// <summary>Gets the command that appends an operation, <see cref="NewOperation"/>.</summary>
    public RelayCommand AddOperationCommand { get; }

    /// <summary>Gets the command that appends a literal, <see cref="NewLiteral"/>.</summary>
    public RelayCommand AddLiteralCommand { get; }

    private DiagramEditor? Editor => _active.Current?.Editor;

    private UmlClassifierShape? Classifier
        => Editor is { Selection.Count: 1 } editor && editor.SelectedShapes is [UmlClassifierShape classifier] ? classifier : null;

    /// <summary>
    /// Reads the selected classifier again. Rows are updated in place while their counts are
    /// unchanged — so a field being typed in keeps the focus — and rebuilt otherwise.
    /// </summary>
    public void Refresh()
    {
        if (_refreshing)
        {
            return;
        }

        _refreshing = true;

        try
        {
            UmlClassifierShape? classifier = Classifier;
            bool sameShape = classifier?.Id == _shownId;
            _shownId = classifier?.Id;

            IsVisible = classifier is not null;
            Kind = classifier?.Kind ?? UmlClassifierKind.Class;
            IsAbstract = classifier?.IsAbstract ?? false;
            CanBeAbstract = classifier?.Kind == UmlClassifierKind.Class;
            IsEnumeration = classifier?.Kind == UmlClassifierKind.Enumeration;
            HasMembers = classifier is not null && !IsEnumeration;
            Name = classifier?.Name ?? string.Empty;

            LoadMembers(Attributes, classifier?.Attributes ?? [], isOperation: false, sameShape);
            LoadMembers(Operations, classifier?.Operations ?? [], isOperation: true, sameShape);
            LoadLiterals(classifier?.Literals ?? [], sameShape);
        }
        finally
        {
            _refreshing = false;
        }
    }

    internal void UpdateMember(bool isOperation, int index, Func<UmlMember, UmlMember> update)
    {
        Update(shape =>
        {
            ImmutableList<UmlMember> list = isOperation ? shape.Operations : shape.Attributes;

            if (index < 0 || index >= list.Count)
            {
                return shape;
            }

            UmlMember member = update(list[index]);

            // The same rule as on the canvas: a parameter list makes an operation.
            if (UmlMemberText.IsOperation(member.Signature) == isOperation)
            {
                return isOperation
                    ? shape with { Operations = list.SetItem(index, member) }
                    : shape with { Attributes = list.SetItem(index, member) };
            }

            return isOperation
                ? shape with { Operations = list.RemoveAt(index), Attributes = shape.Attributes.Add(member) }
                : shape with { Attributes = list.RemoveAt(index), Operations = shape.Operations.Add(member) };
        });
    }

    internal void MoveMember(bool isOperation, int index, int step)
        => Update(shape => isOperation
            ? shape with { Operations = Move(shape.Operations, index, step) }
            : shape with { Attributes = Move(shape.Attributes, index, step) });

    internal void RemoveMember(bool isOperation, int index)
        => Update(shape => isOperation
            ? index < shape.Operations.Count ? shape with { Operations = shape.Operations.RemoveAt(index) } : shape
            : index < shape.Attributes.Count ? shape with { Attributes = shape.Attributes.RemoveAt(index) } : shape);

    internal void SetLiteral(int index, string text)
        => Update(shape => index < shape.Literals.Count ? shape with { Literals = shape.Literals.SetItem(index, text) } : shape);

    internal void MoveLiteral(int index, int step) => Update(shape => shape with { Literals = Move(shape.Literals, index, step) });

    internal void RemoveLiteral(int index)
        => Update(shape => index < shape.Literals.Count ? shape with { Literals = shape.Literals.RemoveAt(index) } : shape);

    private static ImmutableList<T> Move<T>(ImmutableList<T> list, int index, int step)
    {
        int other = index + step;

        return index < 0 || index >= list.Count || other < 0 || other >= list.Count
            ? list
            : list.SetItem(index, list[other]).SetItem(other, list[index]);
    }

    private void Update(Func<UmlClassifierShape, UmlClassifierShape> update)
    {
        if (Classifier is { } classifier && Editor is { } editor)
        {
            editor.UpdateClassifier(classifier.Id, update);
        }

        // A refused change, or none, still reads the document back.
        Refresh();
    }

    private void LoadMembers(ObservableCollection<UmlMemberRowViewModel> rows, ImmutableList<UmlMember> members, bool isOperation, bool sameShape)
    {
        if (!sameShape || rows.Count != members.Count)
        {
            rows.Clear();

            for (int i = 0; i < members.Count; i++)
            {
                rows.Add(new UmlMemberRowViewModel(this, isOperation, i, members.Count));
            }
        }

        for (int i = 0; i < members.Count; i++)
        {
            rows[i].Load(members[i]);
        }
    }

    private void LoadLiterals(ImmutableList<string> literals, bool sameShape)
    {
        if (!sameShape || Literals.Count != literals.Count)
        {
            Literals.Clear();

            for (int i = 0; i < literals.Count; i++)
            {
                Literals.Add(new UmlLiteralRowViewModel(this, i, literals.Count));
            }
        }

        for (int i = 0; i < literals.Count; i++)
        {
            Literals[i].Load(literals[i]);
        }
    }
}
