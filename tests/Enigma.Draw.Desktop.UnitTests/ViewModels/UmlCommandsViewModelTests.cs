using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Interaction;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Uml;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class UmlCommandsViewModelTests
{
    private readonly ActiveSession _active = new();
    private readonly UmlCommandsViewModel _commands;
    private readonly DiagramSession _session = new(
        new DiagramEditor(DiagramDocument.Empty with
        {
            Shapes =
            [
                new UmlClassifierShape { Id = "c" },
                new UmlClassifierShape { Id = "e", Kind = UmlClassifierKind.Enumeration },
                new GeometricShape { Id = "g" },
            ],
        }),
        ApproximateTextMeasurer.Instance);

    private TextEditTarget? _asked;

    public UmlCommandsViewModelTests()
    {
        _commands = new UmlCommandsViewModel(_active);
        _active.Current = _session;
        _session.Interaction.TextEditRequested += (_, target) => _asked = target;
    }

    [Fact]
    public void AClass_TakesAttributesAndOperations()
    {
        _session.Editor.Select(["c"]);

        Assert.Equal((true, false, true), (_commands.IsClassifierSelected, _commands.IsEnumerationSelected, _commands.CanAddMembers));
        Assert.False(_commands.AddLiteralCommand.CanExecute(null));

        _commands.AddOperationCommand.Execute(null);
        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlOperation, -1, IsNew: true), _asked);

        _commands.AddAttributeCommand.Execute(null);
        Assert.Equal(new TextEditTarget("c", TextEditPart.UmlAttribute, -1, IsNew: true), _asked);
    }

    [Fact]
    public void AnEnumeration_TakesLiterals()
    {
        _session.Editor.Select(["e"]);

        Assert.Equal((true, true, false), (_commands.IsClassifierSelected, _commands.IsEnumerationSelected, _commands.CanAddMembers));
        Assert.False(_commands.AddAttributeCommand.CanExecute(null));

        _commands.AddLiteralCommand.Execute(null);
        Assert.Equal(new TextEditTarget("e", TextEditPart.UmlLiteral, -1, IsNew: true), _asked);
    }

    [Fact]
    public void AnythingElse_DisablesThem()
    {
        _session.Editor.Select(["g"]);
        Assert.False(_commands.IsClassifierSelected);
        Assert.False(_commands.AddAttributeCommand.CanExecute(null));

        _session.Editor.Select(["c", "e"]);
        Assert.False(_commands.AddOperationCommand.CanExecute(null));
        Assert.False(_session.Interaction.RequestNewRow(TextEditPart.UmlAttribute));

        _active.Current = null;
        Assert.False(_commands.IsClassifierSelected);
    }
}
