using MediaPilot.Core.Contracts;
using MediaPilot.Platform.Packaging;

namespace MediaPilot.Platform.Startup;

/// <summary>
/// Builds the service of the automatic start that fits the way the program runs.
/// </summary>
public static class StartupServiceFactory
{
    /// <summary>
    /// Builds the service of the automatic start.
    /// </summary>
    /// <param name="executablePath">Path of the application executable.</param>
    /// <returns>
    /// The service of the startup task of the package when the program runs
    /// with a package identity, and the service of the <c>Run</c> key of the
    /// user otherwise.
    /// </returns>
    public static IStartupService Create(string executablePath)
    {
        if (PackageContext.IsPackaged)
        {
            return new PackagedStartupService();
        }

        return new WindowsStartupService(executablePath);
    }
}
