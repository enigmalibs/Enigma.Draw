using System;
using System.IO;
using Enigma.Draw.Core;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests;

/// <summary>
/// The product's name in words is written in more places than the code can reach — the Linux launcher
/// entry, the installer and the uninstaller, the Windows installer — and nothing but this test ties
/// them to <see cref="AppInfo.DisplayName"/>.
/// </summary>
/// <remarks>
/// Here rather than beside <see cref="AppInfo"/>'s own tests: what it checks is how the application is
/// packaged, next to <see cref="AssemblyNameConsistencyTests"/>.
/// </remarks>
public sealed class DisplayNameConsistencyTests
{
    [Fact]
    public void TheLauncherEntryIsNamedAfterTheProduct()
    {
        string[] entry = File.ReadAllLines(Path.Combine(RepositoryRoot.Path, "packaging", "linux", "enigma-draw.desktop.in"));

        Assert.Contains($"Name={AppInfo.DisplayName}", entry);
        Assert.Contains($"GenericName={AppInfo.DisplayName}", entry);
    }

    [Theory]
    [InlineData("install.sh")]
    [InlineData("uninstall.sh")]
    public void TheInstallerAndTheUninstallerSayTheProductsName(string script)
    {
        string text = File.ReadAllText(Path.Combine(RepositoryRoot.Path, "packaging", "linux", script));

        Assert.Contains(AppInfo.DisplayName, text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWindowsInstallerIsNamedAfterTheProduct()
    {
        // The MSI's product name, its install folder and its two shortcuts all take this one line.
        string[] script = File.ReadAllLines(Path.Combine(RepositoryRoot.Path, "packaging", "windows", "buildmsi.ps1"));

        Assert.Contains($"$ProductName = '{AppInfo.DisplayName}'", script);
    }

    [Fact]
    public void TheInstallerAndTheUninstallerNameTheSettingsFolderTheApplicationUses()
    {
        // Both promise to leave it alone, so they had better name the folder it really is.
        foreach (string script in new[] { "install.sh", "uninstall.sh" })
        {
            string text = File.ReadAllText(Path.Combine(RepositoryRoot.Path, "packaging", "linux", script));

            Assert.Contains($"~/.config/{AppInfo.AppDataFolderName}", text, StringComparison.Ordinal);
        }
    }
}
