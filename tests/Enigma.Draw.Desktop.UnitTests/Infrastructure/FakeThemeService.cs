using System;
using System.Collections.Generic;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// Records the themes applied instead of repainting the shared test application.
/// </summary>
internal sealed class FakeThemeService : IThemeService
{
    public List<AppTheme> Applied { get; } = [];

    public event EventHandler? Changed;

    public bool IsDark
    {
        get;
        set
        {
            if (field != value)
            {
                field = value;
                Changed?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    public void Apply(AppTheme theme) => Applied.Add(theme);
}
