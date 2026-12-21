using System;
using System.IO;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests;

/// <summary>
/// What makes one MSI of Enigma Draw replace another: the upgrade code <c>buildmsi.ps1</c> writes into
/// every profile, and the batch twin that runs it.
/// </summary>
public sealed class WindowsInstallerIdentityTests
{
    /// <summary>
    /// The product line's upgrade code, carried by every MSI since the first. A different one installs
    /// a new version beside the old instead of replacing it, so this literal must never change.
    /// </summary>
    private const string UpgradeCode = "45e2ca98-3e0e-477c-8c4b-bd338e963125";

    private static string Script(string name)
        => Path.Combine(RepositoryRoot.Path, "packaging", "windows", name);

    [Fact]
    public void EveryMsiCarriesTheProductLinesUpgradeCode()
    {
        string[] script = File.ReadAllLines(Script("buildmsi.ps1"));

        Assert.Contains($"$UpgradeCode = '{UpgradeCode}'", script);
        Assert.Contains("    upgradeCode   = $UpgradeCode", script);
    }

    [Fact]
    public void TheInstallerScriptIsAscii()
    {
        // Windows PowerShell 5.1 reads a script without a byte-order mark in the ANSI code page, so a
        // non-ASCII character in it would be misread rather than refused.
        byte[] bytes = File.ReadAllBytes(Script("buildmsi.ps1"));

        Assert.DoesNotContain(bytes, value => value > 0x7F);
    }

    [Fact]
    public void TheBatchTwinRunsTheScriptBesideIt()
    {
        string text = File.ReadAllText(Script("buildmsi.bat"));

        Assert.Contains("-ExecutionPolicy Bypass -File \"%~dp0buildmsi.ps1\"", text, StringComparison.Ordinal);
        Assert.Contains("exit /b %ERRORLEVEL%", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheWorkerTheScriptRunsIsVendoredBesideIt()
    {
        string[] script = File.ReadAllLines(Script("buildmsi.ps1"));

        Assert.Contains(script, line => line.Contains("'Enigma.Msi.Worker\\Enigma.Msi.Worker.exe'", StringComparison.Ordinal));
        Assert.True(File.Exists(Script(Path.Combine("Enigma.Msi.Worker", "Enigma.Msi.Worker.exe"))));
        Assert.Single(script, line => line.StartsWith("$UpgradeCode = ", StringComparison.Ordinal));
    }
}
