using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class UmlSerializationTests
{
    [Fact]
    public void AClassifier_RoundTrips_UnderItsDiscriminator()
    {
        UmlClassifierShape shape = new()
        {
            Id = "c",
            Kind = UmlClassifierKind.Class,
            IsAbstract = true,
            Name = "Shape",
            Attributes = [new UmlMember { Visibility = UmlVisibility.Protected, Signature = "id: string", IsStatic = true }],
            Operations = [new UmlMember { Visibility = UmlVisibility.Public, Signature = "Area(): double", IsAbstract = true }],
        };

        string json = DiagramSerializer.Serialize(DiagramDocument.Empty with { Shapes = [shape] });
        UmlClassifierShape back = Assert.IsType<UmlClassifierShape>(Assert.Single(DiagramSerializer.Deserialize(json).Shapes));

        Assert.Contains("\"type\": \"umlClassifier\"", json, System.StringComparison.Ordinal);
        Assert.Contains("\"visibility\": \"protected\"", json, System.StringComparison.Ordinal);
        Assert.Equal((shape.Kind, shape.IsAbstract, shape.Name), (back.Kind, back.IsAbstract, back.Name));
        Assert.Equal(shape.Attributes, back.Attributes);
        Assert.Equal(shape.Operations, back.Operations);
        Assert.Empty(back.Literals);
    }

    [Fact]
    public void TheValidator_RepairsNullsAndAbstractNonClasses()
    {
        const string json = """
            {
              "format": "enigma-draw", "version": 1,
              "shapes": [
                { "type": "umlClassifier", "id": "i", "kind": "interface", "isAbstract": true, "name": null,
                  "attributes": null, "operations": [ null, { "visibility": "public", "signature": null } ] },
                { "type": "umlClassifier", "id": "e", "kind": "enumeration", "literals": [ "A", null, "B" ] }
              ],
              "connectors": []
            }
            """;

        DiagramDocument document = DiagramSerializer.Deserialize(json);

        UmlClassifierShape face = Assert.IsType<UmlClassifierShape>(document.Shapes[0]);
        Assert.False(face.IsAbstract);
        Assert.Equal(string.Empty, face.Name);
        Assert.Empty(face.Attributes);
        Assert.Equal(new UmlMember { Visibility = UmlVisibility.Public, Signature = string.Empty }, Assert.Single(face.Operations));
        Assert.Equal(["A", "B"], ((UmlClassifierShape)document.Shapes[1]).Literals);
    }
}
