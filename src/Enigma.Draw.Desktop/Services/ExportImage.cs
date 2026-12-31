using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// An exported image, with the scale it was drawn at.
/// </summary>
/// <param name="Bitmap">The image.</param>
/// <param name="Scale">Its scale.</param>
/// <param name="RequestedScale">The scale of the settings, which is too large for some diagrams.</param>
public sealed record ExportImage(Bitmap Bitmap, double Scale, double RequestedScale) : IDisposable
{
    /// <summary>
    /// What the status bar says about the image.
    /// </summary>
    /// <param name="verb">What was done with it: <c>Exported</c> or <c>Copied</c>.</param>
    /// <param name="otherwise">What to say when the image has the scale of the settings.</param>
    /// <returns>The scale used when it is lower than the settings', else <paramref name="otherwise"/>.</returns>
    public string Describe(string verb, string otherwise)
        => Scale < RequestedScale
            ? string.Create(CultureInfo.InvariantCulture, $"{verb} at {Scale:0.####}× — the diagram is too large for {RequestedScale:0.##}×")
            : otherwise;

    /// <summary>
    /// Writes the image as a PNG. Compressing a large image takes a second or so, so it is done
    /// on the thread pool; the image must not be disposed of before the task ends.
    /// </summary>
    /// <param name="stream">Where to write.</param>
    /// <param name="cancellationToken">Gives the write up before it starts.</param>
    /// <returns>A task that completes once everything is written.</returns>
    public Task SaveAsync(Stream stream, CancellationToken cancellationToken = default)
        => Task.Run(() => Bitmap.Save(stream, PngBitmapEncoderOptions.Default), cancellationToken);

    /// <inheritdoc />
    public void Dispose() => Bitmap.Dispose();
}
