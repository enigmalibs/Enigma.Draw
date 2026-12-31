using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

[Collection(HeadlessCollection.Name)]
public sealed class ClipboardServiceTests(HeadlessAvaloniaFixture fixture)
{
    private readonly RecordingLogger<ClipboardService> _logger = new();

    [Fact]
    public void ATextAndAnImage_GoThroughTheWindowsClipboard()
        => fixture.RunAsync(async () =>
        {
            Window window = new();
            window.Show();
            ClipboardService service = new(_logger);
            service.SetClipboard(window.Clipboard);

            await service.SetTextAsync("shapes");
            Assert.Equal("shapes", await service.TryGetTextAsync());

            using RenderTargetBitmap image = new(new PixelSize(4, 3));
            await service.SetBitmapAsync(image);
            Assert.Null(await service.TryGetTextAsync());

            Assert.Empty(_logger.Entries);
            window.Close();
        });

    [Fact]
    public void AClipboardThatRefuses_IsLogged_WithoutWhatWasCopied_AndHandedOn()
        => fixture.RunAsync(async () =>
        {
            ClipboardService service = new(_logger);
            service.SetClipboard(RefusingClipboard.Create());
            using RenderTargetBitmap image = new(new PixelSize(4, 3));

            await Assert.ThrowsAnyAsync<ExternalException>(() => service.SetTextAsync("secret"));
            await Assert.ThrowsAnyAsync<ExternalException>(service.TryGetTextAsync);
            await Assert.ThrowsAnyAsync<ExternalException>(() => service.SetBitmapAsync(image));

            Assert.Equal(
                ["The clipboard refused a text of 6 characters.", "The clipboard could not be read.", "The clipboard refused an image of 4 × 3 pixels."],
                _logger.Entries.Select(entry => entry.Message));
            Assert.All(_logger.Entries, entry => Assert.Equal(LogLevel.Warning, entry.Level));
        });

    [Fact]
    public async Task BeforeTheWindowIsThere_ItFails_AsWhenItRefuses()
        => await Assert.ThrowsAsync<InvalidOperationException>(() => new ClipboardService(_logger).SetTextAsync("x"));
}
