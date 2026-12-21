using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Uml;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Views;

[Collection(HeadlessCollection.Name)]
public sealed class UmlInlineEditorTests(HeadlessAvaloniaFixture fixture)
{
    // c: (50, 50); its name block 50–82, its attribute row 86–106.
    private static (Window Window, DiagramView View, DiagramSession Session) Show()
    {
        AvaloniaTextMeasurer measurer = new();
        DiagramSession session = new(
            new DiagramEditor(
                DiagramDocument.Empty with { Shapes = [new UmlClassifierShape { Id = "c", X = 50, Y = 50, Attributes = [UmlMemberText.Parse("- id: int")] }] },
                measurer: measurer),
            measurer);
        DiagramView view = new() { DataContext = new DocumentTabViewModel(session, null, 1) };
        Window window = new() { Content = view, Width = 500, Height = 400 };
        window.Show();
        window.UpdateLayout();

        return (window, view, session);
    }

    private static void DoubleClick(Window window, Point at)
    {
        window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);
        window.MouseDown(at, MouseButton.Left, RawInputModifiers.None);
        window.MouseUp(at, MouseButton.Left, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Press(Window window, Key key, PhysicalKey physical)
    {
        window.KeyPress(key, RawInputModifiers.None, physical, null);
        window.KeyRelease(key, RawInputModifiers.None, physical, null);
        Dispatcher.UIThread.RunJobs();
    }

    private static TextBox Editor(DiagramView view) => view.FindControl<TextBox>("InlineEditor")!;

    private static UmlClassifierShape C(DiagramSession session) => (UmlClassifierShape)session.Editor.Document.Shapes[0];

    [Fact]
    public void EditingAMember_ThenEnter_ChangesIt_AndOpensANewRow()
        => fixture.Run(() =>
        {
            (Window window, DiagramView view, DiagramSession session) = Show();

            DoubleClick(window, new Point(80, 96));
            Assert.Equal(new TextEditTarget("c", TextEditPart.UmlAttribute, 0), view.Editing);
            Assert.Equal("- id: int", Editor(view).Text);
            Assert.Equal(TextAlignment.Left, Editor(view).TextAlignment);

            window.KeyTextInput("+ count: long");
            Press(window, Key.Enter, PhysicalKey.Enter);

            Assert.Equal([UmlMemberText.Parse("+ count: long")], C(session).Attributes);
            Assert.True(Editor(view).IsVisible);
            Assert.Equal(new TextEditTarget("c", TextEditPart.UmlAttribute, -1, IsNew: true), view.Editing);
            Assert.Equal(string.Empty, Editor(view).Text);
            Assert.Equal("+ name: Type", Editor(view).PlaceholderText);

            // The row is typed in the attribute compartment: it is an attribute, and Tab goes on in the
            // operation compartment.
            window.KeyTextInput("+ email: string");
            Press(window, Key.Tab, PhysicalKey.Tab);

            Assert.Equal([UmlMemberText.Parse("+ count: long"), UmlMemberText.Parse("+ email: string")], C(session).Attributes);
            Assert.Equal(new TextEditTarget("c", TextEditPart.UmlOperation, -1, IsNew: true), view.Editing);

            window.KeyTextInput("+ Save");
            Press(window, Key.Enter, PhysicalKey.Enter);

            Assert.Equal([UmlMemberText.Parse("+ Save()")], C(session).Operations);
            Assert.Equal(new TextEditTarget("c", TextEditPart.UmlOperation, -1, IsNew: true), view.Editing);

            Press(window, Key.Escape, PhysicalKey.Escape);
            Assert.False(Editor(view).IsVisible);
            Assert.Equal(2, C(session).Attributes.Count);

            window.Close();
        });

    [Fact]
    public void TheName_IsEditedCentred_AndEnterGoesOnToTheAttributes()
        => fixture.Run(() =>
        {
            (Window window, DiagramView view, DiagramSession session) = Show();

            DoubleClick(window, new Point(110, 70));
            Assert.Equal(new TextEditTarget("c", TextEditPart.UmlName), view.Editing);
            Assert.Equal(HorizontalAlignment.Center, Editor(view).HorizontalContentAlignment);

            window.KeyTextInput("Order");
            Press(window, Key.Enter, PhysicalKey.Enter);
            Press(window, Key.Enter, PhysicalKey.Enter);

            Assert.Equal("Order", C(session).Name);
            Assert.False(Editor(view).IsVisible);
            Assert.Single(C(session).Attributes);

            window.Close();
        });
}
