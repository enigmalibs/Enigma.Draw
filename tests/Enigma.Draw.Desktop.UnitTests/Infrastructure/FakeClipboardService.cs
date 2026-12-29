using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// A clipboard that records what it is given — without touching the developer's own — or refuses it, as a clipboard
/// another program holds open would.
/// </summary>
internal sealed class FakeClipboardService : IClipboardService
{
    /// <summary>
    /// Gets or sets what the next copy or read throws; none, it works.
    /// </summary>
    public Exception? Throws { get; set; }

    /// <summary>
    /// Gets every text copied, in order.
    /// </summary>
    public List<string> Texts { get; } = [];

    /// <summary>
    /// Gets or sets the clipboard's text: the last copied, or one set by the test.
    /// </summary>
    public string? Text { get; set; }

    public Task SetTextAsync(string text)
    {
        if (Throws is { } failure)
        {
            return Task.FromException(failure);
        }

        Texts.Add(text);
        Text = text;

        return Task.CompletedTask;
    }

    public List<Bitmap> Bitmaps { get; } = [];

    public Task SetBitmapAsync(Bitmap bitmap)
    {
        if (Throws is { } failure)
        {
            return Task.FromException(failure);
        }

        Bitmaps.Add(bitmap);

        return Task.CompletedTask;
    }

    public Task<string?> TryGetTextAsync()
        => Throws is { } failure ? Task.FromException<string?>(failure) : Task.FromResult(Text);
}
