using System.IO;
using System.Xml.Linq;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests;

/// <summary>
/// What the publish leaves out. The Windows installer packages the publish folder as it is, so a file
/// that slips into the one is installed by the other, and no build fails for it.
/// </summary>
public sealed class PublishContentTests
{
    [Fact]
    public void ThePublishLeavesOutTheDebugSymbolsOfTheNativeLibraries()
    {
        XDocument project = XDocument.Load(
            Path.Combine(RepositoryRoot.Path, "src", "Enigma.Draw.Desktop", "Enigma.Draw.Desktop.csproj"));

        // The SDK lists the files to publish in this target; an earlier removal would find none.
        XElement target = Assert.Single(
            project.Descendants("Target"),
            element => element.Attribute("AfterTargets")?.Value == "ComputeResolvedFilesToPublishList");
        XElement removal = Assert.Single(target.Descendants("ResolvedFileToPublish"));

        Assert.Equal("@(ResolvedFileToPublish)", removal.Attribute("Remove")?.Value);

        // Both halves matter: without the first the application's own symbols go, without the second
        // the native libraries themselves.
        Assert.Equal(
            "'%(ResolvedFileToPublish.AssetType)' == 'native' and '%(Extension)' == '.pdb'",
            removal.Attribute("Condition")?.Value);
    }
}
