using System;
using System.IO;

namespace MediaPilot.Platform.Packaging;

/// <summary>
/// Identity of the package of the process, when it has one.
/// </summary>
/// <remarks>
/// A program that runs with a package identity (an MSIX package of the
/// Microsoft Store) does not write in the real registry: Windows copies the
/// writes under <c>HKEY_CURRENT_USER</c> to a private hive of the package and
/// removes them when the package is uninstalled. Two behaviors of the program
/// depend on the identity: the data lives in the private folder of the package,
/// and the entry of the <c>Run</c> key never runs, so the startup task of the
/// package has to be used instead.
/// </remarks>
public static class PackageContext
{
    /// <summary>Name of the folder that Windows creates for every package.</summary>
    private const string PackagesFolder = "Packages";

    /// <summary>Name of the folder that holds the private data of the package.</summary>
    private const string LocalCacheFolder = "LocalCache";

    /// <summary>Name of the folder of the local data inside the private folder.</summary>
    private const string LocalFolder = "Local";

    /// <summary>
    /// Indicates whether the process runs with a package identity.
    /// </summary>
    /// <remarks>
    /// The identity is asked to the API of the package itself and not to the
    /// function of the system that returns the name of the package
    /// (<c>GetCurrentPackageFullName</c>): that one answers with
    /// <c>ERROR_INSUFFICIENT_BUFFER</c> for a desktop program of full trust
    /// even when the buffer is large enough, so it cannot tell a packaged
    /// program from an unpacked one.
    /// </remarks>
    public static bool IsPackaged { get; } = DetectPackaged();

    /// <summary>
    /// Name of the family of the package of the process.
    /// </summary>
    /// <remarks>
    /// It is <see langword="null"/> when the process has no package identity.
    /// </remarks>
    public static string? FamilyName { get; } = GetFamilyName();

    /// <summary>
    /// Folder that holds the private data of the package of the process.
    /// </summary>
    /// <remarks>
    /// It is <see langword="null"/> when the process has no package identity.
    /// </remarks>
    public static string? LocalCacheRoot { get; } = BuildLocalCacheRoot();

    /// <summary>
    /// Asks the system whether the process has a package identity.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> when the process runs inside a package.
    /// </returns>
    private static bool DetectPackaged()
    {
        try
        {
            return Windows.ApplicationModel.Package.Current.Id is not null;
        }
        catch (Exception)
        {
            // A program without a package identity has no package, and the
            // property throws when it is asked for one.
            return false;
        }
    }

    /// <summary>
    /// Reads the name of the family of the package of the process.
    /// </summary>
    /// <returns>
    /// The name, or <see langword="null"/> when the process has no package
    /// identity.
    /// </returns>
    private static string? GetFamilyName()
    {
        if (!IsPackaged)
        {
            return null;
        }

        try
        {
            return Windows.ApplicationModel.Package.Current.Id.FamilyName;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Builds the folder that holds the private data of the package.
    /// </summary>
    /// <returns>
    /// The path of the folder, or <see langword="null"/> when the process has
    /// no package identity.
    /// </returns>
    private static string? BuildLocalCacheRoot()
    {
        if (FamilyName is null)
        {
            return null;
        }

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            PackagesFolder,
            FamilyName,
            LocalCacheFolder,
            LocalFolder);
    }
}
