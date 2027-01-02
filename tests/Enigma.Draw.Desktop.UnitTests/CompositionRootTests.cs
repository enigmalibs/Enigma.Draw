using System;
using Avalonia;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Core.Configuration;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.UnitTests.Infrastructure;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests;

/// <summary>
/// The composition root: every registered service resolves, and the window's hosts hand over.
/// </summary>
[Collection(HeadlessCollection.Name)]
public sealed class CompositionRootTests(HeadlessAvaloniaFixture fixture)
{
    [Theory]
    [InlineData(typeof(INavigationService))]
    [InlineData(typeof(IContentDialogService))]
    [InlineData(typeof(IOverlayService))]
    [InlineData(typeof(IInfoBarService))]
    [InlineData(typeof(IFileDialogService))]
    [InlineData(typeof(IFolderDialogService))]
    [InlineData(typeof(MainWindow))]
    [InlineData(typeof(MainWindowViewModel))]
    [InlineData(typeof(ShellPreferences))]
    [InlineData(typeof(ShellViewModel))]
    [InlineData(typeof(SettingsMenuViewModel))]
    [InlineData(typeof(SettingsPageViewModel))]
    [InlineData(typeof(IThemeService))]
    [InlineData(typeof(IMessageService))]
    [InlineData(typeof(ISettingsWriter))]
    [InlineData(typeof(IErrorReporter))]
    [InlineData(typeof(IAppShutdown))]
    [InlineData(typeof(StatusMessages))]
    [InlineData(typeof(WorkspaceViewModel))]
    [InlineData(typeof(StatusBarViewModel))]
    [InlineData(typeof(FileFailures))]
    [InlineData(typeof(IDocumentFiles))]
    [InlineData(typeof(IFilePrompts))]
    [InlineData(typeof(IUnsavedChangesPrompt))]
    [InlineData(typeof(DiagramSessionFactory))]
    [InlineData(typeof(ActiveSession))]
    [InlineData(typeof(ViewCommandsViewModel))]
    [InlineData(typeof(EditCommandsViewModel))]
    [InlineData(typeof(ArrangeCommandsViewModel))]
    [InlineData(typeof(PaletteViewModel))]
    [InlineData(typeof(InspectorViewModel))]
    [InlineData(typeof(IIconPicker))]
    [InlineData(typeof(IFontCatalog))]
    [InlineData(typeof(IClipboardService))]
    [InlineData(typeof(ClipboardService))]
    [InlineData(typeof(IconPickerViewModel))]
    [InlineData(typeof(System.Func<IconPickerViewModel>))]
    [InlineData(typeof(UmlCommandsViewModel))]
    [InlineData(typeof(ExportCommandsViewModel))]
    [InlineData(typeof(IExportService))]
    [InlineData(typeof(ICopyService))]
    [InlineData(typeof(ExportRenderer))]
    [InlineData(typeof(PngRenderer))]
    [InlineData(typeof(ShortcutsViewModel))]
    [InlineData(typeof(System.Func<ShortcutsViewModel>))]
    [InlineData(typeof(IHelpDialogService))]
    [InlineData(typeof(IAboutDialogService))]
    public void TheContainer_ResolvesEveryService(Type serviceType)
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);

            Assert.NotNull(host.Services.GetRequiredService(serviceType));
        });
    }

    [Fact]
    public void TheMainWindow_IsComposedAndItsHostsRegister()
    {
        using TempFolder folder = new();

        fixture.Run(() =>
        {
            using IHost host = BuildHost(folder);
            MainWindow window = host.Services.GetRequiredService<MainWindow>();
            window.DataContext = host.Services.GetRequiredService<MainWindowViewModel>();

            App.RegisterHosts(host.Services, window);

            Assert.Equal("Enigma Draw", window.Title);
        });
    }

    internal static IHost BuildHost(TempFolder folder)
    {
        // Never the user's own settings file, and never their log.
        ConfigLoadResult<AppSettings> settings = SettingsLoader.Load(folder.PathOf(AppPaths.SettingsFileName));

        return App.BuildHost(Application.Current!, settings, folder.PathOf("app.log"));
    }
}
