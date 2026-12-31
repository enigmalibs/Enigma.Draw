using System;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

[Collection(HeadlessCollection.Name)]
public sealed class ExportImageTests(HeadlessAvaloniaFixture fixture)
{
    [Fact]
    public void Save_CompressesAndWrites_AwayFromTheUiThread()
        => fixture.RunAsync(async () =>
        {
            using ExportImage image = new(new RenderTargetBitmap(new PixelSize(40, 30)), 1, 1);
            using WatchedStream stream = new();

            await image.SaveAsync(stream, TestContext.Current.CancellationToken);

            Assert.NotEmpty(stream.WrittenOnUiThread);
            Assert.DoesNotContain(true, stream.WrittenOnUiThread);

            stream.Position = 0;
            using Bitmap read = new(stream);
            Assert.Equal(new PixelSize(40, 30), read.PixelSize);
        });

    // Notes, for each write, whether it came from the UI thread.
    private sealed class WatchedStream : MemoryStream
    {
        public List<bool> WrittenOnUiThread { get; } = [];

        public override void Write(byte[] buffer, int offset, int count)
        {
            WrittenOnUiThread.Add(Dispatcher.UIThread.CheckAccess());
            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            WrittenOnUiThread.Add(Dispatcher.UIThread.CheckAccess());
            base.Write(buffer);
        }
    }
}
