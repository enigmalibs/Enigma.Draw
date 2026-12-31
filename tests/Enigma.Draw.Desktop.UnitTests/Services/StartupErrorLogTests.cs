using System;
using System.IO;
using Enigma.Draw.Core;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class StartupErrorLogTests
{
    [Fact]
    public void TheFailure_IsWritten_WithItsCause_EvenBeforeTheFolderExists()
    {
        using TempFolder folder = new();
        string path = Path.Combine(folder.Root, "logs", "startup-error.log");

        Assert.True(StartupErrorLog.TryWrite(() => path, new InvalidOperationException("No screen.", new IOException("No display."))));

        string written = File.ReadAllText(path);
        Assert.Contains(AppInfo.Version, written, StringComparison.Ordinal);
        Assert.Contains("InvalidOperationException: No screen.", written, StringComparison.Ordinal);
        Assert.Contains("IOException: No display.", written, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNextFailure_ReplacesIt()
    {
        using TempFolder folder = new();
        string path = folder.PathOf("startup-error.log");

        StartupErrorLog.TryWrite(() => path, new InvalidOperationException("First."));
        StartupErrorLog.TryWrite(() => path, new InvalidOperationException("Second."));

        string written = File.ReadAllText(path);
        Assert.DoesNotContain("First.", written, StringComparison.Ordinal);
        Assert.Contains("Second.", written, StringComparison.Ordinal);
    }

    [Fact]
    public void AFileThatCannotBeWritten_IsNotAFailureOfItsOwn()
    {
        using TempFolder folder = new();
        File.WriteAllText(folder.PathOf("logs"), "a file where the folder should be");

        Assert.False(StartupErrorLog.TryWrite(() => Path.Combine(folder.Root, "logs", "startup-error.log"), new InvalidOperationException("x")));
    }

    [Fact]
    public void AFileThatCannotBeLocated_IsNotAFailureOfItsOwn()
        => Assert.False(StartupErrorLog.TryWrite(() => throw new InvalidOperationException("No folder."), new InvalidOperationException("x")));
}
