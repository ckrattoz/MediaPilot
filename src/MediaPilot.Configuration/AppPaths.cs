using System;
using System.IO;

namespace MediaPilot.Configuration;

/// <summary>
/// Local storage paths for the application.
/// </summary>
public static class AppPaths
{
    /// <summary>Name of the application data folder.</summary>
    public const string FolderName = "MediaPilot";

    private static string? _root;

    /// <summary>
    /// Root folder of the application data when the program runs without a
    /// package identity.
    /// </summary>
    public static string DefaultRoot => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        FolderName);

    /// <summary>
    /// Root folder of the application data.
    /// </summary>
    /// <remarks>
    /// It is the default folder, unless the program sets another one because
    /// it runs with a package identity.
    /// </remarks>
    public static string Root => _root ?? DefaultRoot;

    /// <summary>Path of the settings file.</summary>
    public static string SettingsFile => Path.Combine(Root, "settings.json");

    /// <summary>Folder for diagnostic logs.</summary>
    public static string LogsDirectory => Path.Combine(Root, "logs");

    /// <summary>
    /// Sets the root folder of the application data.
    /// </summary>
    /// <remarks>
    /// A program that runs with a package identity keeps its data in the
    /// private folder of the package, and Windows removes that folder when
    /// the package is uninstalled. The program sets that folder on purpose:
    /// otherwise the data of the package and the data of the installer would
    /// live in the same place.
    /// </remarks>
    /// <param name="root">Absolute path of the folder that holds the data.</param>
    public static void SetRoot(string root)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(root);
        _root = root;
    }

    /// <summary>
    /// Makes sure the application data folder exists.
    /// </summary>
    public static void EnsureCreated()
    {
        Directory.CreateDirectory(Root);
        Directory.CreateDirectory(LogsDirectory);
    }
}
