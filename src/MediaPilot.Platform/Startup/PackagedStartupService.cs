using System;
using MediaPilot.Core.Contracts;
using Windows.ApplicationModel;

namespace MediaPilot.Platform.Startup;

/// <summary>
/// Automatic startup through the startup task of the package.
/// </summary>
/// <remarks>
/// A program that runs with a package identity cannot use the <c>Run</c> key of
/// the user: Windows copies the write to a private place of the package and
/// the entry never runs. The package declares a startup task instead, and
/// Windows shows it in the settings of the system and in the Task Manager,
/// where the user can turn it on and off at any moment.
/// </remarks>
public sealed class PackagedStartupService : IStartupService
{
    /// <summary>
    /// Identifier of the startup task, as it is declared in the manifest of the package.
    /// </summary>
    public const string TaskId = "MediaPilotStartup";

    private StartupTask? _task;

    /// <inheritdoc />
    public bool IsEnabled
    {
        get
        {
            var task = GetTask();
            return task is not null && task.State is StartupTaskState.Enabled;
        }
    }

    /// <inheritdoc />
    public bool TrySetEnabled(bool enabled)
    {
        var task = GetTask();
        if (task is null)
        {
            return false;
        }

        try
        {
            if (enabled)
            {
                // A packaged desktop program does not show the dialog of the
                // consent: the task is enabled at once. The decision of the
                // user in the Task Manager still wins, and the task stays
                // disabled when the user turned it off there.
                var state = task.RequestEnableAsync().AsTask().GetAwaiter().GetResult();
                return state is StartupTaskState.Enabled;
            }

            task.Disable();
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Reads the startup task of the package.
    /// </summary>
    /// <remarks>
    /// The task is read once and kept: the call is a trip to the system and
    /// the state of the task does not change while the program runs.
    /// </remarks>
    /// <returns>
    /// The task, or <see langword="null"/> when the package does not declare
    /// it.
    /// </returns>
    private StartupTask? GetTask()
    {
        if (_task is not null)
        {
            return _task;
        }

        try
        {
            _task = StartupTask.GetAsync(TaskId).AsTask().GetAwaiter().GetResult();
        }
        catch (Exception)
        {
            _task = null;
        }

        return _task;
    }
}
