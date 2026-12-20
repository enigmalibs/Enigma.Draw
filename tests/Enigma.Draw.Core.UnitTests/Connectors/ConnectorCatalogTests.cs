using System;
using System.Linq;
using Enigma.Draw.Core.Connectors;
using Enigma.Draw.Core.Model;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Connectors;

public sealed class ConnectorCatalogTests
{
    [Fact]
    public void All_HasTheTwelveKindsOnce_InTheTablesOrder()
        => Assert.Equal(Enum.GetValues<ConnectorKind>(), ConnectorCatalog.All.Select(template => template.Kind));

    [Fact]
    public void TheKinds_FallIntoTwoFamilies()
    {
        Assert.Equal(
            [ConnectorKind.Line, ConnectorKind.Arrow, ConnectorKind.DoubleArrow, ConnectorKind.DashedLine, ConnectorKind.DashedArrow],
            ConnectorCatalog.ByFamily(ConnectorFamily.Standard).Select(template => template.Kind));
        Assert.Equal(7, ConnectorCatalog.ByFamily(ConnectorFamily.Uml).Count);
        Assert.All(ConnectorCatalog.ByFamily(ConnectorFamily.Uml), template => Assert.Equal(ConnectorFamily.Uml, template.Family));
    }

    [Fact]
    public void Find_GivesAKindsEntry()
        => Assert.Equal(new ConnectorTemplate(ConnectorKind.Composition, ConnectorFamily.Uml, "Composition"), ConnectorCatalog.Find(ConnectorKind.Composition));
}
