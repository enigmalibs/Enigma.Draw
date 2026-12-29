using Enigma.Draw.Core.Uml;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Uml;

public sealed class UmlMemberTextTests
{
    [Theory]
    [InlineData("+ name: string", UmlVisibility.Public, "name: string", false, false)]
    [InlineData("- count: int = 0", UmlVisibility.Private, "count: int = 0", false, false)]
    [InlineData("# Save(path: string): bool", UmlVisibility.Protected, "Save(path: string): bool", false, false)]
    [InlineData("~x", UmlVisibility.Package, "x", false, false)]
    [InlineData("name: string", UmlVisibility.None, "name: string", false, false)]
    [InlineData("+ {static} count: int", UmlVisibility.Public, "count: int", true, false)]
    [InlineData("+ count: int {Static}", UmlVisibility.Public, "count: int", true, false)]
    [InlineData("+ static count: int", UmlVisibility.Public, "count: int", true, false)]
    [InlineData("staticValue: int", UmlVisibility.None, "staticValue: int", false, false)]
    [InlineData("# {abstract} Area(): double", UmlVisibility.Protected, "Area(): double", false, true)]
    [InlineData("+ {static} {abstract} Make(): T", UmlVisibility.Public, "Make(): T", true, true)]
    [InlineData("+ Abstract STATIC Make(): T", UmlVisibility.Public, "Make(): T", true, true)]
    [InlineData("  +   name :    string  ", UmlVisibility.Public, "name : string", false, false)]
    [InlineData("", UmlVisibility.None, "", false, false)]
    public void Parse_ReadsTheVisibilityFlagsAndSignature(string line, UmlVisibility visibility, string signature, bool isStatic, bool isAbstract)
        => Assert.Equal(
            new UmlMember { Visibility = visibility, Signature = signature, IsStatic = isStatic, IsAbstract = isAbstract },
            UmlMemberText.Parse(line));

    [Theory]
    [InlineData(UmlVisibility.Public, "name: string", false, false, "+ name: string")]
    [InlineData(UmlVisibility.None, "x", true, false, "{static} x")]
    [InlineData(UmlVisibility.Package, "Run(): void", true, true, "~ {static} {abstract} Run(): void")]
    public void Format_IsReadBackAsTheSameMember(UmlVisibility visibility, string signature, bool isStatic, bool isAbstract, string expected)
    {
        UmlMember member = new() { Visibility = visibility, Signature = signature, IsStatic = isStatic, IsAbstract = isAbstract };

        Assert.Equal(expected, UmlMemberText.Format(member));
        Assert.Equal(member, UmlMemberText.Parse(UmlMemberText.Format(member)));
    }

    [Fact]
    public void Display_ShowsTheSymbolAndSignature_NotTheFlags()
    {
        Assert.Equal("# Area(): double", UmlMemberText.Display(UmlMemberText.Parse("# {abstract} {static} Area(): double")));
        Assert.Equal("x", UmlMemberText.Display(new UmlMember { Signature = "x" }));
    }

    [Theory]
    [InlineData("Save(path: string): bool", true)]
    [InlineData("Run()", true)]
    [InlineData("name: string", false)]
    public void IsOperation_LooksForAParameterList(string signature, bool expected)
        => Assert.Equal(expected, UmlMemberText.IsOperation(signature));

    [Theory]
    [InlineData("Save", "Save()")]
    [InlineData("count: int", "count(): int")]
    [InlineData("name : string", "name(): string")]
    [InlineData("Run(x: int): void", "Run(x: int): void")]
    [InlineData("", "")]
    public void AsOperation_AddsAParameterListAfterTheName(string signature, string expected)
    {
        UmlMember member = new() { Visibility = UmlVisibility.Public, Signature = signature, IsStatic = true };

        Assert.Equal(member with { Signature = expected }, UmlMemberText.AsOperation(member));
    }
}
