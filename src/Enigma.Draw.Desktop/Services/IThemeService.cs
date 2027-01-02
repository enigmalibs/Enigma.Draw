using System;
using Enigma.Draw.Core.Settings;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// Applies the theme setting to the running application.
/// </summary>
public interface IThemeService
{
    /// <summary>
    /// Raised on the UI thread once <see cref="IsDark"/> has changed, the system's own switch included.
    /// </summary>
    event EventHandler? Changed;

    /// <summary>
    /// Repaints the application in the theme asked for.
    /// </summary>
    /// <param name="theme">The theme setting.</param>
    void Apply(AppTheme theme);

    /// <summary>
    /// Gets a value indicating whether the application is shown dark now — the theme chosen, or the
    /// system's when it follows the system. Read on the UI thread.
    /// </summary>
    bool IsDark { get; }
}
