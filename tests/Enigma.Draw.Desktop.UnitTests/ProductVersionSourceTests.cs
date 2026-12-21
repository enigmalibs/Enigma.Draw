using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Enigma.Draw.Core;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests;

/// <summary>
/// The product version is stated once, in <c>Directory.Build.props</c>: the Windows installer's build
/// reads it there, and the application reports what the build stamped from it.
/// </summary>
public sealed class ProductVersionSourceTests
{
    [Fact]
    public void DirectoryBuildProps_StatesOneVersion_OfTheFormTheInstallerAccepts()
    {
        XDocument props = XDocument.Load(Path.Combine(RepositoryRoot.Path, "Directory.Build.props"));

        // buildmsi.ps1 reads /Project/PropertyGroup/Version and refuses anything but X.Y.Z.
        XElement version = Assert.Single(props.Root!.Elements("PropertyGroup").Elements("Version"));
        Assert.Matches(new Regex(@"^\d+\.\d+\.\d+$"), version.Value.Trim());
    }

    [Fact]
    public void NoProjectStatesAVersionOfItsOwn()
    {
        string[] projects = [.. Directory
            .EnumerateFiles(RepositoryRoot.Path, "*.csproj", SearchOption.AllDirectories)
            .Where(path => XDocument.Load(path).Descendants("Version").Any())
            .Select(path => Path.GetRelativePath(RepositoryRoot.Path, path))];

        Assert.Empty(projects);
    }

    [Fact]
    public void TheApplicationReportsTheVersionDirectoryBuildPropsStates()
    {
        XDocument props = XDocument.Load(Path.Combine(RepositoryRoot.Path, "Directory.Build.props"));
        string stated = props.Root!.Elements("PropertyGroup").Elements("Version").Single().Value.Trim();

        Assert.Equal(stated, AppInfo.Version);
    }

    [Fact]
    public void TheDesktopAssemblyCarriesTheSameVersionAsCore()
        => Assert.Equal(
            typeof(AppInfo).Assembly.GetName().Version,
            typeof(App).Assembly.GetName().Version);
}
