using System;
using System.IO;
using Enigma.Configuration;

namespace Enigma.Draw.Core.Settings;

/// <summary>
/// Where the application keeps its files under the per-user application-data root.
/// </summary>
public static class AppPaths
{
    /// <summary>
    /// The settings file's name.
    /// </summary>
    public const string SettingsFileName = "settings.json";

    /// <summary>
    /// The name an unreadable settings file is moved aside to.
    /// </summary>
    public const string QuarantinedSettingsFileName = "settings.invalid.json";

    /// <summary>
    /// The folder the log files are written to.
    /// </summary>
    public const string LogsFolderName = "logs";

    /// <summary>
    /// The current log file's name; older days are archived beside it.
    /// </summary>
    public const string LogFileName = "app.log";

    /// <summary>
    /// The name of the file a failed start leaves in the folder of the logs.
    /// </summary>
    public const string StartupErrorFileName = "startup-error.log";

    /// <summary>
    /// Gets the full path of the settings file.
    /// </summary>
    public static string SettingsFile
        => InApplicationData(SettingsFileName);

    /// <summary>
    /// Gets the full path of the current log file.
    /// </summary>
    public static string LogFile
        => InApplicationData(Path.Combine(LogsFolderName, LogFileName));

    /// <summary>
    /// Gets the full path of the file a failed start leaves.
    /// </summary>
    public static string StartupErrorFile
        => InApplicationData(Path.Combine(LogsFolderName, StartupErrorFileName));

    // A new account may have no ~/.config yet. Without it there is no path to give, and the application
    // could not start.
    private static string InApplicationData(string fileName)
    {
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData, Environment.SpecialFolderOption.Create);

        return ConfigPaths.InApplicationData(AppInfo.AppDataFolderName, fileName);
    }
}
