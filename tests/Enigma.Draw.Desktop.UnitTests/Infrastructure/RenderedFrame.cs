using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The last frame a headless window rendered, read pixel by pixel.
/// </summary>
internal sealed class RenderedFrame : IDisposable
{
    private readonly TopLevel _window;
    private readonly WriteableBitmap _bitmap;
    private readonly ILockedFramebuffer _buffer;

    private RenderedFrame(TopLevel window, WriteableBitmap bitmap)
    {
        _window = window;
        _bitmap = bitmap;
        _buffer = bitmap.Lock();
    }

    public static RenderedFrame Capture(TopLevel window)
    {
        Dispatcher.UIThread.RunJobs();

        return new RenderedFrame(window, window.CaptureRenderedFrame() ?? throw new Xunit.Sdk.XunitException("No frame was rendered."));
    }

    // The pixel at a point of a control, as 0xAARRGGBB whatever the frame's byte order.
    public uint At(Visual control, Point point)
    {
        Point inWindow = control.TranslatePoint(point, _window) ?? throw new Xunit.Sdk.XunitException("Not in the window.");
        double scale = _bitmap.PixelSize.Width / _window.Bounds.Width;
        int x = (int)(inWindow.X * scale);
        int y = (int)(inWindow.Y * scale);
        int offset = (y * _buffer.RowBytes) + (x * 4);

        byte first = Marshal.ReadByte(_buffer.Address, offset);
        byte second = Marshal.ReadByte(_buffer.Address, offset + 1);
        byte third = Marshal.ReadByte(_buffer.Address, offset + 2);
        byte alpha = Marshal.ReadByte(_buffer.Address, offset + 3);

        (byte red, byte blue) = _buffer.Format == PixelFormat.Rgba8888 ? (first, third) : (third, first);

        return ((uint)alpha << 24) | ((uint)red << 16) | ((uint)second << 8) | blue;
    }

    public void Dispose()
    {
        _buffer.Dispose();
        _bitmap.Dispose();
    }
}
