using Enigma.Draw.Core.Settings;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Settings;

/// <summary>
/// The defaults a fresh install starts with.
/// </summary>
public sealed class AppSettingsTests
{
    [Fact]
    public void Theme_FollowsTheSystemByDefault()
        => Assert.Equal(AppTheme.System, new AppSettings().Theme);

    [Fact]
    public void ConnectionHandles_AreOnByDefault()
        => Assert.True(new AppSettings().ShowConnectionHandles);
}
