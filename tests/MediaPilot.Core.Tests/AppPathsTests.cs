using System;
using System.IO;
using MediaPilot.Configuration;

namespace MediaPilot.Core.Tests;

/// <summary>
/// Tests for the paths of the local storage.
/// </summary>
/// <remarks>
/// A program that runs with a package identity keeps its data in the private
/// folder of the package, so the root of the storage can be replaced before
/// the program reads or writes anything.
/// </remarks>
public class AppPathsTests : IDisposable
{
    public AppPathsTests()
    {
        AppPaths.SetRoot(AppPaths.DefaultRoot);
    }

    public void Dispose()
    {
        AppPaths.SetRoot(AppPaths.DefaultRoot);
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void Root_IsTheDefaultFolderWhenNothingOverridesIt()
    {
        Assert.Equal(
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppPaths.FolderName),
            AppPaths.Root);
    }

    [Fact]
    public void SetRoot_MovesTheSettingsFileAndTheLogs()
    {
        var root = Path.Combine(Path.GetTempPath(), "mediapilot-tests", "package");

        AppPaths.SetRoot(root);

        Assert.Equal(root, AppPaths.Root);
        Assert.Equal(Path.Combine(root, "settings.json"), AppPaths.SettingsFile);
        Assert.Equal(Path.Combine(root, "logs"), AppPaths.LogsDirectory);
    }

    [Fact]
    public void SetRoot_RejectsAnEmptyPath()
    {
        Assert.Throws<ArgumentException>(() => AppPaths.SetRoot(" "));
    }
}
