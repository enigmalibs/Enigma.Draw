using System;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Core;
using Enigma.Draw.Core.Configuration;
using Enigma.Draw.Core.Rendering;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Rendering;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Enigma.Logging.NLog;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NLog.Targets;

namespace Enigma.Draw.Desktop.Extensions;

/// <summary>
/// The application's service registrations, grouped the way the composition root adds them.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// How many days of log files are kept.
    /// </summary>
    public const int LogRetentionDays = 14;

    extension(IServiceCollection services)
    {
        /// <summary>
        /// Registers the six Enigma.Avalonia.Desktop services. The library ships no registration of its
        /// own; three of them need a host control and two a storage provider, handed over by the
        /// composition root before the window is shown.
        /// </summary>
        public void AddEnigmaServices()
        {
            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<IContentDialogService, ContentDialogService>();
            services.AddSingleton<IOverlayService, OverlayService>();
            services.AddSingleton<IInfoBarService, InfoBarService>();
            services.AddSingleton<IFileDialogService, FileDialogService>();
            services.AddSingleton<IFolderDialogService, FolderDialogService>();
        }

        /// <summary>
        /// Registers the settings, as loaded before the container was built.
        /// </summary>
        /// <param name="settings">The loaded settings.</param>
        public void AddAppSettings(ConfigLoadResult<AppSettings> settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            services.AddSingleton(settings.Config);
        }

        /// <summary>
        /// Routes <see cref="ILogger{TCategoryName}"/> to a daily file under the application-data folder.
        /// </summary>
        /// <param name="logFilePath">The current log file.</param>
        public void AddAppLogging(string logFilePath)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);

            services.AddLogging(logging =>
            {
                // The generic host installs Console, Debug and EventSource providers. A windowed app
                // has no console to write to, and each of them would compete with the file target.
                logging.ClearProviders();
                logging.SetMinimumLevel(LogLevel.Information);
            });

            services.AddNLogLoggerBuilder(
                AppInfo.AppDataFolderName,
                builder => builder.AddFileTarget(
                    "file",
                    target =>
                    {
                        target.Layout = LoggerProviderBuilder.DefaultLayout;
                        target.FileName = logFilePath;

                        // One file per day, two weeks of history: a desktop app's log is read when
                        // something went wrong recently.
                        target.ArchiveEvery = FileArchivePeriod.Day;
                        target.MaxArchiveDays = LogRetentionDays;
                    },
                    minLevel: LogLevel.Information));
        }

        /// <summary>
        /// Registers the window, its view-models and the application services, all singletons.
        /// </summary>
        public void AddShell()
        {
            services.AddSingleton<MainWindow>();
            services.AddSingleton<MainWindowViewModel>();
            services.AddSingleton<ShellPreferences>();
            services.AddSingleton<ShellViewModel>();
            services.AddSingleton<SettingsMenuViewModel>();
            services.AddSingleton<SettingsPageViewModel>();
            services.AddSingleton<WorkspaceViewModel>();
            services.AddSingleton<StatusBarViewModel>();
            services.AddSingleton<ViewCommandsViewModel>();
            services.AddSingleton<EditCommandsViewModel>();
            services.AddSingleton<ArrangeCommandsViewModel>();
            services.AddSingleton<PaletteViewModel>();
            services.AddSingleton<InspectorViewModel>();
            services.AddSingleton<ConnectorCommandsViewModel>();
            services.AddSingleton<UmlCommandsViewModel>();
            services.AddSingleton<ExportCommandsViewModel>();
            services.AddSingleton<ActiveSession>();

            services.AddSingleton<IThemeService, ThemeService>();
            services.AddSingleton<IMessageService, MessageService>();
            services.AddSingleton<ISettingsWriter, SettingsWriter>();
            services.AddSingleton<IErrorReporter, ErrorReporter>();
            services.AddSingleton<IAppShutdown, AppShutdown>();
            services.AddSingleton<StatusMessages>();
            services.AddSingleton<ClipboardService>();
            services.AddSingleton<IClipboardService>(provider => provider.GetRequiredService<ClipboardService>());

            // The documents: files on disk, the pickers, the unsaved-changes question.
            services.AddSingleton<IDiagramStore>(_ => new DiagramFileStore());
            services.AddSingleton<FileFailures>();
            services.AddSingleton<IDocumentFiles, DocumentFiles>();
            services.AddSingleton<IFilePrompts, FilePrompts>();
            services.AddSingleton<IExportService, ExportService>();
            services.AddSingleton<ICopyService, CopyService>();
            services.AddSingleton<ExportRenderer>();
            services.AddSingleton<PngRenderer>();
            services.AddSingleton<IUnsavedChangesPrompt, UnsavedChangesPrompt>();
            services.AddSingleton<IIconPicker, IconPicker>();
            services.AddSingleton<IFontCatalog, SystemFontCatalog>();
            services.AddTransient<IconPickerViewModel>();
            services.AddSingleton<Func<IconPickerViewModel>>(provider => provider.GetRequiredService<IconPickerViewModel>);
            services.AddTransient<ShortcutsViewModel>();
            services.AddSingleton<Func<ShortcutsViewModel>>(provider => provider.GetRequiredService<ShortcutsViewModel>);
            services.AddSingleton<IHelpDialogService, HelpDialogService>();
            services.AddSingleton<IAboutDialogService, AboutDialogService>();
            services.AddSingleton<DiagramSessionFactory>();
            services.AddSingleton<ITextMeasurer, AvaloniaTextMeasurer>();
        }
    }
}
