using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class ConnectorAppearanceTests
{
    [Theory]
    [InlineData(ConnectorKind.Line, StrokeDash.Solid, ConnectorCap.None, ConnectorCap.None, ConnectorFamily.Standard, "Line")]
    [InlineData(ConnectorKind.Arrow, StrokeDash.Solid, ConnectorCap.None, ConnectorCap.FilledArrow, ConnectorFamily.Standard, "Arrow")]
    [InlineData(ConnectorKind.DoubleArrow, StrokeDash.Solid, ConnectorCap.FilledArrow, ConnectorCap.FilledArrow, ConnectorFamily.Standard, "Double arrow")]
    [InlineData(ConnectorKind.DashedLine, StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.None, ConnectorFamily.Standard, "Dashed line")]
    [InlineData(ConnectorKind.DashedArrow, StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.FilledArrow, ConnectorFamily.Standard, "Dashed arrow")]
    [InlineData(ConnectorKind.Association, StrokeDash.Solid, ConnectorCap.None, ConnectorCap.None, ConnectorFamily.Uml, "Association")]
    [InlineData(ConnectorKind.DirectedAssociation, StrokeDash.Solid, ConnectorCap.None, ConnectorCap.OpenArrow, ConnectorFamily.Uml, "Directed association")]
    [InlineData(ConnectorKind.Inheritance, StrokeDash.Solid, ConnectorCap.None, ConnectorCap.HollowTriangle, ConnectorFamily.Uml, "Inheritance")]
    [InlineData(ConnectorKind.Implementation, StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.HollowTriangle, ConnectorFamily.Uml, "Implementation")]
    [InlineData(ConnectorKind.Dependency, StrokeDash.Dashed, ConnectorCap.None, ConnectorCap.OpenArrow, ConnectorFamily.Uml, "Dependency")]
    [InlineData(ConnectorKind.Aggregation, StrokeDash.Solid, ConnectorCap.HollowDiamond, ConnectorCap.None, ConnectorFamily.Uml, "Aggregation")]
    [InlineData(ConnectorKind.Composition, StrokeDash.Solid, ConnectorCap.FilledDiamond, ConnectorCap.None, ConnectorFamily.Uml, "Composition")]
    public void EachKind_HasTheTablesAppearance(ConnectorKind kind, StrokeDash dash, ConnectorCap source, ConnectorCap target, ConnectorFamily family, string name)
    {
        Assert.Equal(new ConnectorAppearance(dash, source, target), ConnectorAppearance.For(kind));
        Assert.Equal(family, ConnectorAppearance.FamilyOf(kind));
        Assert.Equal(name, ConnectorAppearance.DisplayNameOf(kind));
    }
}
