using System;
using Enigma.Draw.Core;

namespace Enigma.Draw.Desktop.ViewModels;

/// <summary>
/// What the About dialog says: the product, its version, the build it was cut from and the copyright.
/// </summary>
public sealed class AboutViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AboutViewModel"/> class, about this build.
    /// </summary>
    public AboutViewModel()
        : this(AppInfo.DisplayName, AppInfo.Version, AppInfo.BuildSha, AppInfo.Copyright)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AboutViewModel"/> class.
    /// </summary>
    /// <param name="displayName">The product's name.</param>
    /// <param name="version">The product version.</param>
    /// <param name="buildSha">The short revision of the build, or <see langword="null"/>.</param>
    /// <param name="copyright">The copyright notice, or an empty string.</param>
    public AboutViewModel(string displayName, string version, string? buildSha, string copyright)
    {
        DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
        Version = version ?? throw new ArgumentNullException(nameof(version));
        BuildSha = string.IsNullOrWhiteSpace(buildSha) ? null : buildSha;
        Copyright = copyright ?? string.Empty;
    }

    /// <summary>Gets the product's name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the product version.</summary>
    public string Version { get; }

    /// <summary>Gets the short revision the build was cut from, or <see langword="null"/> when it recorded none.</summary>
    public string? BuildSha { get; }

    /// <summary>Gets the version line: <c>Version 0.1.0</c>, with the build in brackets when there is one.</summary>
    public string VersionLine => BuildSha is null ? $"Version {Version}" : $"Version {Version} ({BuildSha})";

    /// <summary>Gets the copyright notice, or an empty string when the assembly carries none.</summary>
    public string Copyright { get; }

    /// <summary>Gets a value indicating whether there is a copyright notice to show.</summary>
    public bool HasCopyright => Copyright.Length > 0;
}
