using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Enigma.Avalonia.Desktop.Services;
using Enigma.Draw.Core;
using Enigma.Draw.Core.Configuration;
using Enigma.Draw.Core.Serialization;
using Enigma.Draw.Core.Settings;
using Enigma.Draw.Desktop.Extensions;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Draw.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Enigma.Draw.Desktop;

/// <summary>
/// The application object, and the composition root.
/// </summary>
public partial class App : Application
{
    /// <inheritdoc />
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    /// <inheritdoc />
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Read before the container is built, not from it: the theme has to be right before the
            // window is shown. An unreadable file is moved aside and the defaults are used.
            ConfigLoadResult<AppSettings> settings = SettingsLoader.Load(AppPaths.SettingsFile);
            RequestedThemeVariant = ThemeService.ToVariant(settings.Config.Value.Theme);

            IHost host = BuildHost(this, settings, AppPaths.LogFile);

            // Started, never run: the Avalonia lifetime owns the message loop; the host only supplies
            // configuration, logging and services.
            host.Start();

            IServiceProvider services = host.Services;
            ILogger<App> logger = services.GetRequiredService<ILogger<App>>();

            if (settings.Failure is not null)
            {
                logger.LogWarning(
                    settings.Failure,
                    "The settings file could not be read; running on defaults. Quarantined to: {QuarantinedFile}. Changes will be discarded: {PersistenceDisabled}.",
                    settings.QuarantinedFilePath ?? "(not moved)",
                    settings.PersistenceDisabled);
            }

            MainWindow window = services.GetRequiredService<MainWindow>();
            MainWindowViewModel viewModel = services.GetRequiredService<MainWindowViewModel>();
            window.DataContext = viewModel;
            RegisterHosts(services, window);

            desktop.MainWindow = window;

            IErrorReporter errors = services.GetRequiredService<IErrorReporter>();
            InstallErrorReporter(errors, logger);

            // Posted, so the window is on screen before the first file is read, and any message a
            // failed read raises has a window to appear in.
            string[] args = desktop.Args ?? [];
            string folder = Environment.CurrentDirectory;
            Dispatcher.UIThread.Post(() => StartAsync(viewModel.Workspace, args, folder).Forget(errors));
            logger.LogInformation("{DisplayName} {Version} started.", AppInfo.DisplayName, AppInfo.Version);

            desktop.Exit += (_, _) => OnExit(host, logger);
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>
    /// Builds the host with every application service registered.
    /// </summary>
    /// <param name="application">The running application, which the theme service drives.</param>
    /// <param name="settings">The settings, loaded before the container.</param>
    /// <param name="logFilePath">Where the log is written.</param>
    /// <returns>The host, not started.</returns>
    internal static IHost BuildHost(Application application, ConfigLoadResult<AppSettings> settings, string logFilePath)
    {
        ArgumentNullException.ThrowIfNull(application);

        // A desktop app must not depend on its working directory, so configuration is read beside the
        // executable rather than from wherever the process happened to be launched.
        HostApplicationBuilder builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            ContentRootPath = AppContext.BaseDirectory,
        });

        builder.Services.AddSingleton(application);
        builder.Services.AddAppSettings(settings);
        builder.Services.AddAppLogging(logFilePath);
        builder.Services.AddEnigmaServices();
        builder.Services.AddSingleton(new FailureText(logFilePath));
        builder.Services.AddShell();

        return builder.Build();
    }

    /// <summary>
    /// Hands the window's host controls and storage provider to the Enigma services. Has to run before
    /// the window is shown: a service whose host is unregistered throws on first use.
    /// </summary>
    /// <param name="services">The container.</param>
    /// <param name="window">The main window.</param>
    internal static void RegisterHosts(IServiceProvider services, MainWindow window)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(window);

        services.GetRequiredService<IContentDialogService>().RegisterHost(window.HostDialog);
        services.GetRequiredService<IOverlayService>().RegisterHost(window.HostOverlay);
        services.GetRequiredService<IInfoBarService>().RegisterHost(window.HostInfoBar);
        services.GetRequiredService<IFileDialogService>().SetStorageProvider(window.StorageProvider);
        services.GetRequiredService<IFolderDialogService>().SetStorageProvider(window.StorageProvider);
        services.GetRequiredService<ClipboardService>().SetClipboard(window.Clipboard);
        services.GetRequiredService<ActiveSession>().PendingInputCommitter = window.CommitPendingInput;
    }

    // The safety net: a command or a posted callback that throws is reported and the application stays
    // alive, so the user can still save. A failure that reaches the AppDomain cannot be stopped; it is
    // logged before the process goes.
    private static void InstallErrorReporter(IErrorReporter reporter, ILogger<App> logger)
    {
        Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            reporter.Report(e.Exception, "dispatcher");
            e.Handled = true;
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            reporter.Report(e.Exception, "unobserved task");
            e.SetObserved();
        };

        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            logger.LogCritical(e.ExceptionObject as Exception, "Unhandled exception; the application is terminating.");
    }

    // The arguments are looked at on the disk away from the UI thread, before the start runs.
    private static async Task StartAsync(WorkspaceViewModel workspace, IReadOnlyList<string> args, string folder)
    {
        StartupFiles startup = await Task.Run(() => StartupFiles.Parse(args, folder, File.Exists, Directory.Exists));
        await workspace.StartAsync(startup);
    }

    private static void OnExit(IHost host, ILogger<App> logger)
    {
        logger.LogInformation("{DisplayName} is shutting down.", AppInfo.DisplayName);

        // The exit handler cannot await; the host has nothing slow to stop, so a bounded wait is enough.
        host.StopAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult();
        host.Dispose();
    }
}
