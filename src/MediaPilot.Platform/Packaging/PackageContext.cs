using System;
using System.IO;
using System.Runtime.InteropServices;

namespace MediaPilot.Platform.Packaging;

/// <summary>
/// Identity of the package of the process, when it has one.
/// </summary>
/// <remarks>
/// A program that runs with a package identity (an MSIX package of the
/// Microsoft Store) does not write in the real file system and does not write
/// in the real registry: Windows copies the writes to a private place of the
/// package and removes them when the package is uninstalled. Two behaviors of
/// the program depend on it: the data lives in the private folder of the
/// package, and the entry of the <c>Run</c> key never runs, so the startup
/// task of the package has to be used instead.
/// </remarks>
public static partial class PackageContext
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
    public static bool IsPackaged { get; } = !string.IsNullOrEmpty(GetCurrentPackageFullName());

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

    /// <summary>Size of the buffer that reads the name of the package.</summary>
    /// <remarks>
    /// The name of a package is short: the longest one that Windows builds
    /// fits in this buffer with room to spare.
    /// </remarks>
    private const int PackageNameLength = 512;

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int GetCurrentPackageFullName(Span<char> packageFullName, ref uint packageFullNameLength);

    /// <summary>
    /// Reads the full name of the package of the process.
    /// </summary>
    /// <returns>
    /// The full name, or <see langword="null"/> when the process has no
    /// package identity.
    /// </returns>
    private static string? GetCurrentPackageFullName()
    {
        var buffer = new char[PackageNameLength];
        var length = (uint)buffer.Length;

        // The call fails with ERROR_INSUFFICIENT_BUFFER when the process has
        // no package identity, and it fills the buffer with the name of the
        // package when it has one.
        return GetCurrentPackageFullName(buffer, ref length) == 0
            ? buffer.AsSpan().TrimEnd('\0').ToString()
            : null;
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
