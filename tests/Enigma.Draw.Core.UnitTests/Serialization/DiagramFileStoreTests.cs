using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Serialization;

public sealed class DiagramFileStoreTests
{
    [Fact]
    public async Task SaveThenLoad_GivesTheDocumentBack()
    {
        using TempDirectory folder = new();
        string path = folder.PathOf("diagram.edraw");
        DiagramDocument document = TestDocuments.Everything();
        DiagramFileStore store = new();

        await store.SaveAsync(path, document, TestContext.Current.CancellationToken);
        DiagramDocument loaded = await store.LoadAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal(DiagramSerializer.Serialize(document), DiagramSerializer.Serialize(loaded));
        Assert.Equal(DiagramSerializer.Serialize(document), await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TheFileIsUtf8WithoutABom()
    {
        using TempDirectory folder = new();
        string path = folder.PathOf("diagram.edraw");

        await new DiagramFileStore().SaveAsync(path, DiagramDocument.Empty, TestContext.Current.CancellationToken);

        Assert.Equal((byte)'{', (await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken))[0]);
    }

    [Fact]
    public async Task AFileOverTheCap_IsTooLarge()
    {
        using TempDirectory folder = new();
        string path = folder.PathOf("big.edraw");
        await File.WriteAllTextAsync(path, DiagramSerializer.Serialize(DiagramDocument.Empty), TestContext.Current.CancellationToken);

        DiagramFormatException exception = await Assert.ThrowsAsync<DiagramFormatException>(
            () => new DiagramFileStore(maximumBytes: 10).LoadAsync(path, TestContext.Current.CancellationToken));

        Assert.Equal(DiagramFormatError.TooLarge, exception.Error);
    }

    [Fact]
    public async Task SavingOverAnExistingFile_ReplacesIt_AndLeavesNoTemporaryFile()
    {
        using TempDirectory folder = new();
        string path = folder.PathOf("diagram.edraw");
        await File.WriteAllTextAsync(path, "old content", TestContext.Current.CancellationToken);

        await new DiagramFileStore().SaveAsync(path, TestDocuments.Everything(), TestContext.Current.CancellationToken);

        Assert.Equal(["diagram.edraw"], Directory.GetFiles(folder.Root).Select(Path.GetFileName));
        Assert.StartsWith("{", await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken), System.StringComparison.Ordinal);
    }

    [Fact]
    public async Task AMissingFile_ThrowsAnIoException()
    {
        using TempDirectory folder = new();

        await Assert.ThrowsAnyAsync<IOException>(() => new DiagramFileStore().LoadAsync(folder.PathOf("none.edraw"), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AFailedSave_DeletesItsTemporaryFile()
    {
        using TempDirectory folder = new();
        string target = folder.PathOf("taken");
        Directory.CreateDirectory(target);

        // The target is a folder: the move over it fails after the temporary file was written.
        await Assert.ThrowsAnyAsync<IOException>(() => new DiagramFileStore().SaveAsync(target, DiagramDocument.Empty, TestContext.Current.CancellationToken));

        Assert.Empty(Directory.GetFiles(folder.Root));
    }
}
