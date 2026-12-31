using System;
using System.IO;
using System.Threading.Tasks;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

public sealed class DocumentFilesTests
{
    private readonly FakeDiagramStore _store = new();
    private readonly FakeMessageService _messages = new();
    private readonly RecordingLogger<FileFailures> _logger = new();
    private readonly StatusMessages _status = new();

    private DocumentFiles Files => new(_store, new FileFailures(_messages, new FailureText("/logs/app.log"), _logger), _status);

    public static TheoryData<Exception, string> LoadFailures => new()
    {
        { new DiagramFormatException(DiagramFormatError.Malformed, "x"), "damaged" },
        { new DiagramFormatException(DiagramFormatError.NotADiagram, "x"), "not an Enigma Draw diagram" },
        { new DiagramFormatException(DiagramFormatError.NewerVersion, "x"), "newer version" },
        { new DiagramFormatException(DiagramFormatError.TooLarge, "x"), "too large" },
        { new FileNotFoundException("x"), "File not found" },
        { new IOException("Developer text"), "/logs/app.log" },
        { new UnauthorizedAccessException("x"), "permission" },
    };

    [Theory]
    [MemberData(nameof(LoadFailures))]
    public async Task EachLoadFailure_IsReportedOnce_AndReturnsNull(Exception failure, string reason)
    {
        _store.LoadFailure = failure;

        DiagramDocument? document = await Files.TryLoadAsync("/work/flow.edraw");

        Assert.Null(document);
        (string title, string message) = Assert.Single(_messages.Errors);
        Assert.Equal("Could not open flow.edraw", title);
        Assert.Contains(reason, message, StringComparison.Ordinal);
        Assert.Same(failure, Assert.Single(_logger.Entries).Exception);
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    public async Task EachSaveFailure_IsReportedOnce_AndReturnsFalse(Type failure)
    {
        _store.SaveFailure = (Exception)Activator.CreateInstance(failure)!;

        bool saved = await Files.TrySaveAsync("/work/flow.edraw", DiagramDocument.Empty);

        Assert.False(saved);
        Assert.Equal("Could not save flow.edraw", Assert.Single(_messages.Errors).Title);
        Assert.Null(_status.Current);
    }

    [Fact]
    public async Task ASuccessfulSave_IsAnnouncedInTheStatusBar()
    {
        Assert.True(await Files.TrySaveAsync("/work/flow.edraw", DiagramDocument.Empty));

        Assert.Equal("Saved /work/flow.edraw", _status.Current);
        Assert.Empty(_messages.Errors);
    }
}
