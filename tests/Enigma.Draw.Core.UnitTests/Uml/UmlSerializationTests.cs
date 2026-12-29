using System.Linq;
using Enigma.Draw.Core.Editing;
using Enigma.Draw.Core.Geometry;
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

    [Fact]
    public void AClassDiagramBuiltInTheEditor_ReopensUnchanged()
    {
        DiagramEditor editor = new(DiagramDocument.Empty);
        string Add(string key, double x) => editor.AddFromTemplate(ShapeCatalog.Find(key)!, new Point2D(x, 100)).Id;
        string shape = Add("uml-abstract-class", 100);
        string drawable = Add("uml-interface", 400);
        string group = Add("uml-class", 700);
        string color = Add("uml-enumeration", 1000);
        editor.UpdateClassifier(shape, c => c with { Operations = [UmlMemberText.Parse("+ {abstract} Area(): double")] });
        editor.UpdateClassifier(group, c => c with { Attributes = [UmlMemberText.Parse("- {static} count: int")] });
        editor.UpdateClassifier(color, c => c with { Literals = ["Red", "Blue"] });

        int next = 0;

        foreach ((string from, string to, ConnectorKind kind) in new[]
        {
            (shape, drawable, ConnectorKind.Implementation),
            (group, shape, ConnectorKind.Inheritance),
            (group, shape, ConnectorKind.Composition),
            (group, drawable, ConnectorKind.Aggregation),
            (shape, color, ConnectorKind.Dependency),
        })
        {
            editor.AddConnector(new Connector { Id = $"k{next++}", Kind = kind, Source = ConnectorEnd.Attached(from), Target = ConnectorEnd.Attached(to), SourceLabel = "1", TargetLabel = "0..*" });
        }

        string saved = DiagramSerializer.Serialize(editor.Document);
        DiagramEditor reopened = new(DiagramSerializer.Deserialize(saved));

        Assert.Equal(saved, DiagramSerializer.Serialize(reopened.Document));
        Assert.False(reopened.IsDirty);
        Assert.Equal(4, reopened.Document.Shapes.OfType<UmlClassifierShape>().Count());
        Assert.Equal(5, reopened.Document.Connectors.Count);
    }
}

