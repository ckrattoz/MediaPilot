using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediaPilot.Core;
using MediaPilot.Core.Contracts;

namespace MediaPilot.UI.ViewModels;

/// <summary>
/// State and commands of the settings panel.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore _settingsStore;
    private readonly IHotkeyService _hotkeyService;
    private readonly IStartupService _startupService;

    /// <summary>
    /// State of the notice of the first run.
    /// </summary>
    /// <remarks>
    /// The panel does not show it, so it keeps the value that is already
    /// stored: saving the settings must not make the notice appear again.
    /// </remarks>
    private bool _onboardingCompleted;

    /// <summary>
    /// Initializes the view model.
    /// </summary>
    /// <param name="settingsStore">Settings store.</param>
    /// <param name="hotkeyService">Global shortcut service.</param>
    /// <param name="startupService">Automatic startup service.</param>
    public SettingsViewModel(
        ISettingsStore settingsStore,
        IHotkeyService hotkeyService,
        IStartupService startupService)
    {
        ArgumentNullException.ThrowIfNull(settingsStore);
        ArgumentNullException.ThrowIfNull(hotkeyService);
        ArgumentNullException.ThrowIfNull(startupService);

        _settingsStore = settingsStore;
        _hotkeyService = hotkeyService;
        _startupService = startupService;

        Load(_settingsStore.Load());
    }

    /// <summary>Shortcut bindings shown in the panel.</summary>
    public ObservableCollection<HotkeyBindingViewModel> Hotkeys { get; } = [];

    /// <summary>Indicates whether the global shortcuts are active.</summary>
    [ObservableProperty]
    private bool _hotkeysEnabled;

    /// <summary>Indicates whether the volume notifications are shown.</summary>
    [ObservableProperty]
    private bool _showNotifications;

    /// <summary>Indicates whether the application starts with Windows.</summary>
    [ObservableProperty]
    private bool _startWithWindows;

    /// <summary>User interface theme preference.</summary>
    [ObservableProperty]
    private ThemePreference _theme = ThemePreference.Auto;

    /// <summary>
    /// Raised when the view model has applied and saved the changes.
    /// </summary>
    public event EventHandler? Saved;

    /// <summary>
    /// Loads the settings into the view model.
    /// </summary>
    /// <param name="settings">Settings to display.</param>
    public void Load(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        HotkeysEnabled = settings.HotkeysEnabled;
        ShowNotifications = settings.ShowNotifications;
        StartWithWindows = settings.StartWithWindows;
        Theme = settings.Theme;
        _onboardingCompleted = settings.OnboardingCompleted;

        Hotkeys.Clear();
        foreach (var binding in settings.Hotkeys)
        {
            Hotkeys.Add(new HotkeyBindingViewModel(binding));
        }
    }

    /// <summary>
    /// Applies the settings: persists them, reconfigures the shortcuts and updates
    /// the automatic startup.
    /// </summary>
    [RelayCommand]
    private void Save()
    {
        var settings = new AppSettings
        {
            HotkeysEnabled = HotkeysEnabled,
            ShowNotifications = ShowNotifications,
            StartWithWindows = StartWithWindows,
            Theme = Theme,
            OnboardingCompleted = _onboardingCompleted,
            Hotkeys = [.. Hotkeys
                .Where(h => h.Gesture is not null)
                .Select(h => new HotkeyBinding(h.Gesture!.Value, h.Command))],
        };

        if (!_startupService.TrySetEnabled(settings.StartWithWindows))
        {
            // The system did not accept the change: the user may have turned
            // the startup task of the package off in the Task Manager, and the
            // program cannot undo that decision. The switch returns to the
            // state that is really active.
            StartWithWindows = _startupService.IsEnabled;

            settings = new AppSettings
            {
                HotkeysEnabled = settings.HotkeysEnabled,
                ShowNotifications = settings.ShowNotifications,
                StartWithWindows = StartWithWindows,
                Theme = settings.Theme,
                OnboardingCompleted = settings.OnboardingCompleted,
                Hotkeys = settings.Hotkeys,
            };
        }

        _settingsStore.Save(settings);

        ReapplyHotkeys(settings);

        Saved?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Discards the changes and shows the stored settings again.
    /// </summary>
    [RelayCommand]
    private void Cancel() => Load(_settingsStore.Load());

    private void ReapplyHotkeys(AppSettings settings)
    {
        _hotkeyService.UnregisterAll();

        if (!settings.HotkeysEnabled)
        {
            return;
        }

        foreach (var binding in settings.Hotkeys)
        {
            _hotkeyService.Register(binding.Gesture, binding.Command);
        }
    }
}
