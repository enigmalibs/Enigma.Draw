using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class UmlTextEditingTests
{
    private DiagramSession _session = SessionWith(new UmlClassifierShape { Id = "c", X = 100, Y = 100 });

    private static DiagramSession SessionWith(Shape shape)
    {
        DiagramSession session = new(new DiagramEditor(DiagramDocument.Empty with { Shapes = [shape] }), ApproximateTextMeasurer.Instance);
        session.Viewport.Size = new Size2D(800, 600);

        return session;
    }

    private UmlClassifierShape C => (UmlClassifierShape)_session.Editor.Document.Shapes[0];

    private TextEditTarget? Commit(TextEditTarget target, string text, CommitReason reason = CommitReason.Enter)
        => TextEditing.Commit(_session, target, text, reason);

    private static TextEditTarget New(TextEditPart part) => new("c", part, -1, IsNew: true);

    private static UmlMember Member(string line) => UmlMemberText.Parse(line);

    [Fact]
    public void ANewClass_IsTypedWithoutTheMouse()
    {
        TextEditTarget? next = Commit(new TextEditTarget("c", TextEditPart.UmlName), "Order");
        Assert.Equal(New(TextEditPart.UmlAttribute), next);

        next = Commit(next!, "- id: int", CommitReason.Tab);
        Assert.Equal(New(TextEditPart.UmlOperation), next);

        next = Commit(next!, "+ Total(): decimal");
        Assert.Equal(New(TextEditPart.UmlOperation), next);

        Assert.Null(Commit(next!, string.Empty));

        Assert.Equal("Order", C.Name);
        Assert.Equal([Member("- id: int")], C.Attributes);
        Assert.Equal([Member("+ Total(): decimal")], C.Operations);

        _session.Editor.Undo();
        _session.Editor.Undo();
        _session.Editor.Undo();
        Assert.Equal(UmlClassifierShape.DefaultName, C.Name);
        Assert.False(_session.Editor.CanUndo);
    }

    [Fact]
    public void EachAddedRow_GrowsTheBoxByALine()
    {
        Commit(New(TextEditPart.UmlAttribute), "a: int");
        double before = C.Height;

        Commit(New(TextEditPart.UmlAttribute), "b: int");

        Assert.Equal(before + UmlClassifierLayout.LineHeight, C.Height);
    }

    [Fact]
    public void AnAttributeEditedWithAParameterList_StaysAnAttribute()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Attributes = [Member("a: int"), Member("b: int")] });

        TextEditTarget? next = Commit(new TextEditTarget("c", TextEditPart.UmlAttribute, 0), "+ Run(): void");

        Assert.Equal([Member("+ Run(): void"), Member("b: int")], C.Attributes);
        Assert.Empty(C.Operations);
        Assert.Equal(New(TextEditPart.UmlAttribute), next);
    }

    [Theory]
    [InlineData("+ Save", "+ Save()")]
    [InlineData("count: int", "count(): int")]
    [InlineData("# Load(path: string): bool", "# Load(path: string): bool")]
    public void TheOperationsPlus_AddsAnOperation_WhateverIsTyped(string typed, string expected)
    {
        TextEditTarget? next = Commit(New(TextEditPart.UmlOperation), typed);

        Assert.Equal([Member(expected)], C.Operations);
        Assert.Empty(C.Attributes);
        Assert.Equal(New(TextEditPart.UmlOperation), next);
    }

    [Fact]
    public void TheAttributesPlus_AddsAnAttribute_EvenWithAParameterList()
    {
        TextEditTarget? next = Commit(New(TextEditPart.UmlAttribute), "callback()");

        Assert.Equal([Member("callback()")], C.Attributes);
        Assert.Empty(C.Operations);
        Assert.Equal(New(TextEditPart.UmlAttribute), next);
    }

    [Fact]
    public void AnOperationEditedWithoutAParameterList_StaysAnOperation()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Operations = [Member("Go()"), Member("Stop()")] });

        Commit(new TextEditTarget("c", TextEditPart.UmlOperation, 1), "Halt: void");

        Assert.Equal([Member("Go()"), Member("Halt(): void")], C.Operations);
        Assert.Empty(C.Attributes);
    }

    [Fact]
    public void AnEditedMember_IsReplacedInPlace()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Attributes = [Member("a: int"), Member("b: int")] });

        Commit(new TextEditTarget("c", TextEditPart.UmlAttribute, 0), "+ {static} a: long");

        Assert.Equal([Member("+ {static} a: long"), Member("b: int")], C.Attributes);
    }

    [Fact]
    public void EmptyingAMember_RemovesIt_AndEndsTheEntry()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Operations = [Member("Go()")] });

        Assert.Null(Commit(new TextEditTarget("c", TextEditPart.UmlOperation, 0), "   "));

        Assert.Empty(C.Operations);
        Assert.True(_session.Editor.CanUndo);
    }

    [Fact]
    public void Tab_GoesOnInTheOtherCompartment()
    {
        Assert.Equal(New(TextEditPart.UmlOperation), Commit(New(TextEditPart.UmlAttribute), "x: int", CommitReason.Tab));
        Assert.Equal(New(TextEditPart.UmlAttribute), Commit(New(TextEditPart.UmlOperation), "Go()", CommitReason.Tab));
        Assert.Equal(New(TextEditPart.UmlAttribute), Commit(new TextEditTarget("c", TextEditPart.UmlName), "C", CommitReason.Tab));
    }

    [Fact]
    public void AnEnumeration_TakesLiterals()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Kind = UmlClassifierKind.Enumeration });

        TextEditTarget? next = Commit(new TextEditTarget("c", TextEditPart.UmlName), "Color");
        Assert.Equal(New(TextEditPart.UmlLiteral), next);
        Assert.Equal(New(TextEditPart.UmlLiteral), Commit(next!, " Red "));
        Assert.Equal(New(TextEditPart.UmlLiteral), Commit(New(TextEditPart.UmlLiteral), "Blue", CommitReason.Tab));
        Commit(new TextEditTarget("c", TextEditPart.UmlLiteral, 0), "Crimson");
        Assert.Equal(["Crimson", "Blue"], C.Literals);

        Assert.Null(Commit(new TextEditTarget("c", TextEditPart.UmlLiteral, 1), string.Empty));
        Assert.Equal(["Crimson"], C.Literals);
        Assert.Null(Commit(New(TextEditPart.UmlLiteral), string.Empty));
    }

    [Fact]
    public void ALostFocus_NeverGoesOn()
    {
        Assert.Null(Commit(new TextEditTarget("c", TextEditPart.UmlName), "Name", CommitReason.FocusLost));
        Assert.Null(Commit(New(TextEditPart.UmlAttribute), "a: int", CommitReason.FocusLost));
        Assert.Equal("Name", C.Name);
        Assert.Single(C.Attributes);
    }

    [Fact]
    public void AnEmptyName_IsKept()
    {
        Commit(new TextEditTarget("c", TextEditPart.UmlName), "  ");

        Assert.Equal(UmlClassifierShape.DefaultName, C.Name);
        Assert.False(_session.Editor.CanUndo);
    }

    [Fact]
    public void TheTexts_AreTheNameTheFormattedMemberOrNothingForANewRow()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Name = "Order", Attributes = [Member("+ {static} n: int")] });

        Assert.Equal("Order", TextEditing.GetText(_session.Editor.Document, new TextEditTarget("c", TextEditPart.UmlName)));
        Assert.Equal("+ {static} n: int", TextEditing.GetText(_session.Editor.Document, new TextEditTarget("c", TextEditPart.UmlAttribute, 0)));
        Assert.Equal(string.Empty, TextEditing.GetText(_session.Editor.Document, New(TextEditPart.UmlAttribute)));
    }

    [Fact]
    public void TheEditor_SitsOnTheRow_OrWhereTheNewRowWillBe()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", X = 100, Y = 100, Attributes = [Member("a: int")] });

        Assert.Equal(new Rect2D(100, 106, 120, 20), TextEditing.GetWorldBounds(_session, new TextEditTarget("c", TextEditPart.UmlName)));
        Assert.Equal(new Rect2D(100, 136, 120, 20), TextEditing.GetWorldBounds(_session, new TextEditTarget("c", TextEditPart.UmlAttribute, 0)));
        Assert.Equal(new Rect2D(100, 156, 120, 20), TextEditing.GetWorldBounds(_session, New(TextEditPart.UmlAttribute)));
        Assert.Equal(new Rect2D(100, 164, 120, 20), TextEditing.GetWorldBounds(_session, New(TextEditPart.UmlOperation)));
    }

    [Fact]
    public void ARotatedClassifier_IsEditedLevel_OnItsCentre()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", X = 100, Y = 100, Rotation = 30 });
        Point2D centre = C.Center;

        Assert.Equal(new Rect2D(centre.X - 60, centre.Y - 10, 120, 20), TextEditing.GetWorldBounds(_session, new TextEditTarget("c", TextEditPart.UmlName)));
    }

    [Fact]
    public void UpdateClassifier_IsNoStepWhenNothingChanges_AndWorksWhenPinned()
    {
        _session = SessionWith(new UmlClassifierShape { Id = "c", Pinned = true, Attributes = [Member("a: int")] });

        Assert.False(_session.Editor.UpdateClassifier("c", shape => shape with { Attributes = [Member("a: int")] }));
        Assert.True(_session.Editor.UpdateClassifier("c", shape => shape with { Name = "Locked" }));
        Assert.Equal("Locked", C.Name);
    }
}
