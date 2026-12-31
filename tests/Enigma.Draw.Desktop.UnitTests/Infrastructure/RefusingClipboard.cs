using System;
using System.Reflection;
using System.Runtime.InteropServices;
using Avalonia.Input.Platform;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// A clipboard another program holds open: everything asked of it fails, as it does on Windows.
/// </summary>
/// <remarks>A proxy, because Avalonia lets no one else implement <see cref="IClipboard"/>.</remarks>
public class RefusingClipboard : DispatchProxy
{
    /// <summary>
    /// Makes one.
    /// </summary>
    /// <returns>The clipboard.</returns>
    public static IClipboard Create() => Create<IClipboard, RefusingClipboard>();

    /// <inheritdoc />
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        => throw new COMException("OpenClipboard failed", unchecked((int)0x800401D0));
}
