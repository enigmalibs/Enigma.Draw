using System;
using System.IO;
using Enigma.Configuration;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class FailureTextTests
{
    private readonly FailureText _text = new("/logs/app.log");

    [Theory]
    [InlineData(unchecked((int)0x80070070), "not enough space")]
    [InlineData(28, "not enough space")]
    [InlineData(122, "not enough space")]
    [InlineData(unchecked((int)0x80070020), "Another application")]
    [InlineData(5, "/logs/app.log")]
    public void AFailureOfTheDisk_IsToldByItsCode(int code, string expected)
    {
        string reason = _text.ReasonFor(new IOException("Developer text", code));

        Assert.Contains(expected, reason, StringComparison.Ordinal);
        Assert.DoesNotContain("Developer text", reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AFullDisk_IsRecognised()
    {
        Assert.SkipUnless(OperatingSystem.IsLinux(), "/dev/full, on which every write finds the disk full, is a Linux device.");

        Exception failure = Assert.ThrowsAny<IOException>(() =>
        {
            using FileStream full = new("/dev/full", FileMode.Open, FileAccess.Write, FileShare.ReadWrite, bufferSize: 0);
            full.Write([1]);
        });

        Assert.Equal("There is not enough space on the disk.", _text.ReasonFor(failure));
    }

    [Fact]
    public void AFileInUse_IsRecognised()
    {
        using TempFolder folder = new();
        string path = folder.PathOf("busy.edraw");
        using FileStream busy = new(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

        Exception failure = Assert.ThrowsAny<IOException>(() => File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None));

        Assert.Equal("Another application is using the file.", _text.ReasonFor(failure));
    }

    [Fact]
    public void AFailureOfTheSettingsFile_IsToldByItsCause()
        => Assert.Contains("permission", _text.ReasonFor(new EnigmaConfigurationException("Developer text", new UnauthorizedAccessException("x"))), StringComparison.Ordinal);

    [Fact]
    public void AnUnexpectedError_PointsToTheLog()
        => Assert.Contains("/logs/app.log", _text.Unexpected, StringComparison.Ordinal);
}
