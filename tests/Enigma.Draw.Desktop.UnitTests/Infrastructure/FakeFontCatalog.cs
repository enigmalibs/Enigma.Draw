using System.Collections.Generic;
using Enigma.Draw.Desktop.Services;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// A fixed list of font families, counting how often it was read.
/// </summary>
internal sealed class FakeFontCatalog : IFontCatalog
{
    private readonly IReadOnlyList<string> _families;

    public FakeFontCatalog(params string[] families) => _families = families.Length > 0 ? families : ["DejaVu Sans", "DejaVu Serif"];

    public int Reads { get; private set; }

    public IReadOnlyList<string> Families
    {
        get
        {
            Reads++;
            return _families;
        }
    }
}
