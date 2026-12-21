using Enigma.Draw.Core;
using Enigma.Draw.Desktop.ViewModels;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class AboutViewModelTests
{
    [Fact]
    public void TheVersionLine_ShowsTheBuild_WhenThereIsOne()
    {
        Assert.Equal("Version 0.1.0 (abc1234)", new AboutViewModel("Enigma Draw", "0.1.0", "abc1234", "© 2026").VersionLine);
        Assert.Equal("Version 0.1.0", new AboutViewModel("Enigma Draw", "0.1.0", null, "© 2026").VersionLine);
        Assert.Equal("Version 0.1.0", new AboutViewModel("Enigma Draw", "0.1.0", " ", "© 2026").VersionLine);
    }

    [Fact]
    public void AnEmptyCopyright_IsHidden()
    {
        Assert.False(new AboutViewModel("Enigma Draw", "0.1.0", null, string.Empty).HasCopyright);
        Assert.True(new AboutViewModel("Enigma Draw", "0.1.0", null, "© 2026").HasCopyright);
    }

    [Fact]
    public void ByDefault_ItIsAboutThisBuild()
    {
        AboutViewModel about = new();

        Assert.Equal(("Enigma Draw", AppInfo.Version, AppInfo.Copyright), (about.DisplayName, about.Version, about.Copyright));
        Assert.StartsWith($"Version {AppInfo.Version}", about.VersionLine, System.StringComparison.Ordinal);
    }
}
