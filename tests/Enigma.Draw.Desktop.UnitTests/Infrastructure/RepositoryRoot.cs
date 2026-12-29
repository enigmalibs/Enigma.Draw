using System;
using System.IO;

namespace Enigma.Draw.Desktop.UnitTests.Infrastructure;

/// <summary>
/// The repository's root, for the tests that read files the build does not copy — the packaging
/// scripts above all.
/// </summary>
internal static class RepositoryRoot
{
    private const string SolutionFile = "Enigma.Draw.slnx";

    private static readonly Lazy<string> Root = new(Find);

    /// <summary>
    /// Gets the first directory above the test's output that holds the solution.
    /// </summary>
    public static string Path => Root.Value;

    private static string Find()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(System.IO.Path.Combine(directory.FullName, SolutionFile)))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException($"No {SolutionFile} was found above {AppContext.BaseDirectory}.");
    }
}
