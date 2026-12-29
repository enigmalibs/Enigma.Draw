using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Enigma.Draw.Core.Rendering;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Reads the pixels of a bitmap, as 0xAARRGGBB, whatever its byte order.
/// </summary>
internal sealed class BitmapPixels : IDisposable
{
    private readonly WriteableBitmap _copy;
    private readonly ILockedFramebuffer _buffer;

    public BitmapPixels(Bitmap bitmap)
    {
        _copy = new WriteableBitmap(bitmap.PixelSize, bitmap.Dpi, PixelFormat.Bgra8888, AlphaFormat.Premul);
        _buffer = _copy.Lock();
        bitmap.CopyPixels(_buffer);
    }

    public PixelSize Size => _copy.PixelSize;

    public static uint Argb(ColorValue color) => ((uint)color.A << 24) | ((uint)color.R << 16) | ((uint)color.G << 8) | color.B;

    public uint At(int x, int y)
    {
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
        _copy.Dispose();
    }
}
