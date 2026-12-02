using MediaPilot.Platform.Packaging;
using MediaPilot.Platform.Startup;

namespace MediaPilot.Platform.Tests;

/// <summary>
/// Tests for the identity of the package of the process and for the service of
/// the automatic start that it chooses.
/// </summary>
/// <remarks>
/// The tests run in a process without a package identity, which is the same
/// situation as the program when it is installed with the installer. The
/// detection has to answer that the process has no package, the factory has to
/// build the service of the <c>Run</c> key of the user, and the service of
/// the startup task has to fail without breaking anything.
/// </remarks>
public class PackageContextTests
{
    [Fact]
    public void IsPackaged_IsFalseInAProcessWithoutPackageIdentity()
    {
        Assert.False(PackageContext.IsPackaged);
    }

    [Fact]
    public void FamilyName_IsNullInAProcessWithoutPackageIdentity()
    {
        Assert.Null(PackageContext.FamilyName);
    }

    [Fact]
    public void LocalCacheRoot_IsNullInAProcessWithoutPackageIdentity()
    {
        Assert.Null(PackageContext.LocalCacheRoot);
    }

    [Fact]
    public void Create_BuildsTheServiceOfTheRunKeyWithoutAPackageIdentity()
    {
        var service = StartupServiceFactory.Create(@"C:\Program Files\MediaPilot\MediaPilot.App.exe");

        Assert.IsType<WindowsStartupService>(service);
    }

    [Fact]
    public void PackagedStartupService_FailsWithoutTheTaskOfThePackage()
    {
        var service = new PackagedStartupService();

        Assert.False(service.IsEnabled);
        Assert.False(service.TrySetEnabled(true));
        Assert.False(service.TrySetEnabled(false));
    }
}
