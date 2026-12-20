using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Controls;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Controls;

[Collection(HeadlessCollection.Name)]
public sealed class ConnectorThumbnailTests(HeadlessAvaloniaFixture fixture)
{
    public static TheoryData<ConnectorKind> Kinds => [.. Enum.GetValues<ConnectorKind>()];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryKind_DrawsSomething(ConnectorKind kind)
        => fixture.Run(() =>
        {
            ConnectorThumbnail thumbnail = new() { Kind = kind, Width = 40, Height = 24 };
            Window window = new() { Content = new Border { Background = Brushes.White, Child = thumbnail }, Width = 100, Height = 100 };
            window.Show();
            window.UpdateLayout();
            int drawn = 0;

            using (RenderedFrame frame = RenderedFrame.Capture(window))
            {
                for (int x = 2; x < 38; x++)
                {
                    drawn += frame.At(thumbnail, new Point(x, 12)) != 0xFFFFFFFF ? 1 : 0;
                }
            }

            Assert.True(drawn > 20, $"{kind}: {drawn} pixels drawn on the middle row.");
            window.Close();
        });
}
