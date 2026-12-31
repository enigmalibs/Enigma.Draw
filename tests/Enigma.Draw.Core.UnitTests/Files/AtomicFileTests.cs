using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Draw.Core.Files;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Files;

public sealed class AtomicFileTests
{
    private const UnixFileMode Private = UnixFileMode.UserRead | UnixFileMode.UserWrite;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static Task WriteAsync(string path, string text)
        => AtomicFile.WriteAsync(path, (stream, token) => stream.WriteAsync(Encoding.UTF8.GetBytes(text), token).AsTask(), Token);

    [Fact]
    public async Task ANewFile_IsWritten_AndNothingElseIsLeft()
    {
        using TempDirectory folder = new();

        await WriteAsync(folder.PathOf("a.txt"), "new");

        Assert.Equal("new", File.ReadAllText(folder.PathOf("a.txt")));
        Assert.Equal(["a.txt"], Directory.GetFileSystemEntries(folder.Root).Select(Path.GetFileName));
    }

    [Fact]
    public async Task AWriteThatFails_LeavesThePreviousFile_AndNoTemporaryOne()
    {
        using TempDirectory folder = new();
        string path = folder.PathOf("a.txt");
        await File.WriteAllTextAsync(path, "old", Token);

        await Assert.ThrowsAsync<IOException>(() => AtomicFile.WriteAsync(
            path,
            async (stream, token) =>
            {
                await stream.WriteAsync("half"u8.ToArray(), token);
                throw new IOException("The disk is full.");
            },
            Token));

        Assert.Equal("old", File.ReadAllText(path));
        Assert.Equal(["a.txt"], Directory.GetFileSystemEntries(folder.Root).Select(Path.GetFileName));
    }

    [Theory]
    [InlineData(Private)]
    [InlineData(Private | UnixFileMode.GroupRead | UnixFileMode.GroupWrite | UnixFileMode.OtherRead | UnixFileMode.OtherWrite)]
    public async Task ThePermissionsOfAnExistingFile_AreKept(UnixFileMode mode)
    {
        if (OperatingSystem.IsWindows())
        {
            Assert.Skip("Unix permissions.");
            return;
        }

        using TempDirectory folder = new();
        string path = folder.PathOf("a.txt");
        await File.WriteAllTextAsync(path, "old", Token);
        File.SetUnixFileMode(path, mode);

        await WriteAsync(path, "new");

        Assert.Equal("new", File.ReadAllText(path));
        Assert.Equal(mode, File.GetUnixFileMode(path));
    }

    [Fact]
    public async Task ASymbolicLink_StaysOne_AndTheFileItLeadsToIsWritten()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Making a link needs a privilege on Windows.");
        using TempDirectory folder = new();
        Directory.CreateDirectory(folder.PathOf("real"));
        string target = folder.PathOf(Path.Combine("real", "a.txt"));
        await File.WriteAllTextAsync(target, "old", Token);
        File.CreateSymbolicLink(folder.PathOf("second.txt"), Path.Combine("real", "a.txt"));
        File.CreateSymbolicLink(folder.PathOf("first.txt"), "second.txt");

        await WriteAsync(folder.PathOf("first.txt"), "new");

        Assert.Equal("new", File.ReadAllText(target));
        Assert.Equal("second.txt", new FileInfo(folder.PathOf("first.txt")).LinkTarget);
        Assert.Equal(Path.Combine("real", "a.txt"), new FileInfo(folder.PathOf("second.txt")).LinkTarget);
    }

    [Fact]
    public async Task AReadOnlyFile_IsRefused_AndUnchanged()
    {
        Assert.SkipWhen(Environment.IsPrivilegedProcess, "A privileged process may write any file.");
        using TempDirectory folder = new();
        string path = folder.PathOf("a.txt");
        await File.WriteAllTextAsync(path, "old", Token);
        File.SetAttributes(path, FileAttributes.ReadOnly);

        try
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => WriteAsync(path, "new"));

            Assert.Equal("old", File.ReadAllText(path));
            Assert.Equal(["a.txt"], Directory.GetFileSystemEntries(folder.Root).Select(Path.GetFileName));
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }
}
