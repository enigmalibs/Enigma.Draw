using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Media;

namespace Enigma.Draw.Desktop.Services;

/// <summary>
/// The font families installed on the machine, read once, when first asked for.
/// </summary>
public sealed class SystemFontCatalog : IFontCatalog
{
    private readonly Lazy<IReadOnlyList<string>> _families = new(Read);

    /// <inheritdoc />
    public IReadOnlyList<string> Families => _families.Value;

    private static IReadOnlyList<string> Read()
        => [.. FontManager.Current.SystemFonts
            .Select(family => family.Name)
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Order(StringComparer.CurrentCultureIgnoreCase)];
}
