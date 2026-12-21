using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class UmlInspectorViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new UmlClassifierShape
                {
                    Id = "c",
                    Name = "Order",
                    IsAbstract = true,
                    Attributes = [UmlMemberText.Parse("- id: int"), UmlMemberText.Parse("- total: decimal")],
                    Operations = [UmlMemberText.Parse("+ Save(): void")],
                },
                new UmlClassifierShape { Id = "e", Kind = UmlClassifierKind.Enumeration, Literals = ["Red", "Green"] },
                new GeometricShape { Id = "g" },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    private readonly UmlInspectorViewModel _uml;

    public UmlInspectorViewModelTests()
    {
        _active.Current = _session;
        _uml = new InspectorViewModel(_active, new ArrangeCommandsViewModel(_active), new FakeIconPicker(), new FakeFontCatalog()).Uml;
        Editor.Select(["c"]);
    }

    private DiagramEditor Editor => _session.Editor;

    private UmlClassifierShape C => (UmlClassifierShape)Editor.Document.Shapes[0];

    private UmlClassifierShape E => (UmlClassifierShape)Editor.Document.Shapes[1];

    private void AssertOneStep()
    {
        Assert.True(Editor.CanUndo);
        Editor.Undo();
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void ItShows_ForOneClassifierOnly()
    {
        Assert.True(_uml.IsVisible);
        Assert.Equal(("Order", true, true, true, false), (_uml.Name, _uml.IsAbstract, _uml.CanBeAbstract, _uml.HasMembers, _uml.IsEnumeration));
        Assert.Equal(["id: int", "total: decimal"], _uml.Attributes.Select(row => row.Signature));
        Assert.Equal(UmlVisibility.Private, _uml.Attributes[0].Visibility.Value);
        Assert.True(_uml.Operations.Single().IsOperation);

        Editor.Select(["g"]);
        Assert.False(_uml.IsVisible);
        Assert.Empty(_uml.Attributes);

        Editor.Select(["c", "e"]);
        Assert.False(_uml.IsVisible);
    }

    [Fact]
    public void AddingAndRemoving_AreOneStepEach()
    {
        _uml.AddAttributeCommand.Execute(null);
        Assert.Equal(UmlMemberText.Parse(UmlInspectorViewModel.NewAttribute), C.Attributes[2]);
        Assert.Equal(3, _uml.Attributes.Count);
        AssertOneStep();

        _uml.AddOperationCommand.Execute(null);
        Assert.Equal(UmlMemberText.Parse(UmlInspectorViewModel.NewOperation), C.Operations[1]);
        AssertOneStep();

        _uml.Attributes[0].RemoveCommand.Execute(null);
        Assert.Equal([UmlMemberText.Parse("- total: decimal")], C.Attributes);
        AssertOneStep();
    }

    [Fact]
    public void MovingUpAndDown_SwapsNeighbours()
    {
        Assert.False(_uml.Attributes[0].MoveUpCommand.CanExecute(null));
        Assert.False(_uml.Attributes[1].MoveDownCommand.CanExecute(null));

        _uml.Attributes[1].MoveUpCommand.Execute(null);
        Assert.Equal(["total: decimal", "id: int"], C.Attributes.Select(member => member.Signature));
        Assert.Equal("total: decimal", _uml.Attributes[0].Signature);
        AssertOneStep();

        _uml.Attributes[0].MoveDownCommand.Execute(null);
        Assert.Equal(["total: decimal", "id: int"], C.Attributes.Select(member => member.Signature));
        AssertOneStep();
    }

    [Fact]
    public void TheFields_EditTheMember()
    {
        _uml.Attributes[0].Signature = "  key: Guid ";
        Assert.Equal("key: Guid", C.Attributes[0].Signature);
        AssertOneStep();

        _uml.Attributes[0].Visibility = UmlVisibilityChoice.For(UmlVisibility.Protected);
        Assert.Equal(UmlVisibility.Protected, C.Attributes[0].Visibility);
        AssertOneStep();

        _uml.Attributes[0].IsStatic = true;
        Assert.True(C.Attributes[0].IsStatic);
        AssertOneStep();

        _uml.Operations[0].IsAbstract = true;
        Assert.True(C.Operations[0].IsAbstract);
        AssertOneStep();
    }

    [Fact]
    public void AnEmptySignature_IsRefused()
    {
        UmlMemberRowViewModel row = _uml.Attributes[0];

        row.Signature = "   ";

        Assert.Equal("id: int", row.Signature);
        Assert.False(Editor.CanUndo);
    }

    [Fact]
    public void AMember_StaysInItsCompartment_AndAnOperationKeepsAParameterList()
    {
        _uml.Attributes[1].Signature = "Total(): decimal";

        Assert.Equal(["id: int", "Total(): decimal"], C.Attributes.Select(member => member.Signature));
        Assert.Equal(["Save(): void"], C.Operations.Select(member => member.Signature));
        Assert.Single(_uml.Operations);
        AssertOneStep();

        _uml.Operations[0].Signature = "saved: bool";
        Assert.Equal(["saved(): bool"], C.Operations.Select(member => member.Signature));
        Assert.Equal(["id: int", "total: decimal"], C.Attributes.Select(member => member.Signature));
    }

    [Fact]
    public void TheKind_KeepsTheMembers_AndOnlyAClassIsAbstract()
    {
        _uml.Kind = UmlClassifierKind.Interface;
        Assert.Equal((UmlClassifierKind.Interface, false), (C.Kind, C.IsAbstract));
        Assert.False(_uml.CanBeAbstract);
        AssertOneStep();

        _uml.Kind = UmlClassifierKind.Enumeration;
        Assert.Equal(2, C.Attributes.Count);
        Assert.True(_uml.IsEnumeration);
        Assert.False(_uml.HasMembers);

        _uml.Kind = UmlClassifierKind.Class;
        _uml.IsAbstract = true;
        Assert.True(C.IsAbstract);

        _uml.Kind = UmlClassifierKind.Interface;
        _uml.IsAbstract = true;
        Assert.False(C.IsAbstract);
    }

    [Fact]
    public void TheName_IsTrimmed_AndNeverEmpty()
    {
        _uml.Name = " Invoice ";
        Assert.Equal("Invoice", C.Name);

        _uml.Name = string.Empty;
        Assert.Equal("Invoice", C.Name);
        Assert.Equal("Invoice", _uml.Name);
    }

    [Fact]
    public void AnEnumerationsLiterals_AreEdited()
    {
        Editor.Select(["e"]);

        _uml.AddLiteralCommand.Execute(null);
        Assert.Equal(["Red", "Green", UmlInspectorViewModel.NewLiteral], E.Literals);

        _uml.Literals[2].Text = " Blue ";
        _uml.Literals[2].MoveUpCommand.Execute(null);
        _uml.Literals[0].RemoveCommand.Execute(null);
        _uml.Literals[0].Text = string.Empty;

        Assert.Equal(["Blue", "Green"], E.Literals);
        Assert.Equal(["Blue", "Green"], _uml.Literals.Select(row => row.Text));
    }

    [Fact]
    public void Rows_SurviveAnUnrelatedChange()
    {
        UmlMemberRowViewModel first = _uml.Attributes[0];

        Editor.SetColor(ShapeColor.Green);
        _uml.Attributes[1].Signature = "sum: decimal";

        Assert.Same(first, _uml.Attributes[0]);

        Editor.Undo();
        Editor.Undo();
        Assert.Same(first, _uml.Attributes[0]);
        Assert.Equal("total: decimal", _uml.Attributes[1].Signature);
    }

    [Fact]
    public void TheInspectorHeading_NamesTheClassifier()
    {
        InspectorViewModel inspector = new(_active, new ArrangeCommandsViewModel(_active), new FakeIconPicker(), new FakeFontCatalog());

        Assert.Equal("Abstract class", inspector.Heading);
        Editor.Select(["e"]);
        Assert.Equal("Enumeration", inspector.Heading);
    }
}
