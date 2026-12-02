namespace MediaPilot.Core;

/// <summary>
/// Policy of the entry of the automatic start.
/// </summary>
/// <remarks>
/// The installer registers the program in the <c>Run</c> key of the user,
/// because Windows Installer only removes the registry values that the
/// package itself wrote, and the entry has to disappear with the program.
/// The entry is therefore there even when the user has not asked for the
/// automatic start, and the program has to decide what to do with it when it
/// is started by it.
/// </remarks>
public static class StartupPolicy
{
    /// <summary>
    /// Indicates whether the program has to remove the entry of the automatic
    /// start and end, instead of running normally.
    /// </summary>
    /// <param name="startedByInstaller">
    /// Whether the program was started by the entry that the installer
    /// registered.
    /// </param>
    /// <param name="startWithWindows">
    /// Whether the user enabled the automatic start.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the entry has to be removed and the
    /// program has to end.
    /// </returns>
    public static bool ShouldDisableAndExit(bool startedByInstaller, bool startWithWindows)
    {
        return startedByInstaller && !startWithWindows;
    }

    /// <summary>
    /// Indicates whether the setting of the application has to adopt the state
    /// of the startup task of the system.
    /// </summary>
    /// <remarks>
    /// A program that runs with a package identity does not own the entry of
    /// the automatic start: the startup task belongs to the package, and the
    /// user can turn it on and off in the settings of Windows or in the Task
    /// Manager at any moment. The setting of the application follows the
    /// system instead of fighting it.
    ///
    /// A program without a package identity keeps the entry of the <c>Run</c>
    /// key, which it owns, and the setting of the user always wins.
    /// </remarks>
    /// <param name="packaged">
    /// Whether the program runs with a package identity.
    /// </param>
    /// <param name="systemEnabled">
    /// Whether the startup task of the system is enabled.
    /// </param>
    /// <param name="startWithWindows">
    /// Whether the user enabled the automatic start.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the setting has to be replaced with the
    /// state of the system.
    /// </returns>
    public static bool ShouldAdoptSystemState(bool packaged, bool systemEnabled, bool startWithWindows)
    {
        return packaged && systemEnabled != startWithWindows;
    }
}
