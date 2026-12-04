using MediaPilot.Platform.Volume;

namespace MediaPilot.Platform.Tests;

/// <summary>
/// A fact that only runs on a machine with a default output audio device.
/// </summary>
/// <remarks>
/// The continuous integration runs on a machine without a sound card, so the
/// test of the device of the system is skipped there instead of failing. The
/// rest of the tests of the volume controller use a device of their own and
/// run everywhere.
/// </remarks>
public sealed class RequiresOutputDeviceFactAttribute : FactAttribute
{
    /// <summary>
    /// Initializes the attribute and skips the test when the machine has no
    /// output device.
    /// </summary>
    public RequiresOutputDeviceFactAttribute()
    {
        using var controller = new WindowsVolumeController();

        if (!controller.TryGetVolume(out _))
        {
            Skip = "The machine has no default output audio device.";
        }
    }
}
