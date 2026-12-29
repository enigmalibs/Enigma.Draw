using Avalonia;
using Avalonia.Styling;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.Services;

/// <summary>
/// The theme setting mapped onto the application's requested variant.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class ThemeServiceTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(AppTheme.Dark, "Dark")]
    [InlineData(AppTheme.Light, "Light")]
    [InlineData(AppTheme.System, "Default")]
    public void ToVariant_MapsEachSetting(AppTheme theme, string variant)
        => Assert.Equal(variant, ThemeService.ToVariant(theme).Key.ToString());

    [Fact]
    public void Apply_SetsTheApplicationsRequestedVariant()
        => fixture.Run(() =>
        {
            Application application = Application.Current!;
            ThemeVariant? before = application.RequestedThemeVariant;

            try
            {
                new ThemeService(application).Apply(AppTheme.Dark);
                Assert.Equal(ThemeVariant.Dark, application.RequestedThemeVariant);

                new ThemeService(application).Apply(AppTheme.Light);
                Assert.Equal(ThemeVariant.Light, application.RequestedThemeVariant);
            }
            finally
            {
                application.RequestedThemeVariant = before;
            }
        });
}
