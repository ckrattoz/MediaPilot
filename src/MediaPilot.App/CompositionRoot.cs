using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using MediaPilot.App.Logging;
using MediaPilot.Configuration;
using MediaPilot.Core;
using MediaPilot.Core.Contracts;
using MediaPilot.Core.Services;
using MediaPilot.Localization;
using MediaPilot.Localization.Resources;
using MediaPilot.Platform.Hotkeys;
using MediaPilot.Platform.Interop;
using MediaPilot.Platform.Instance;
using MediaPilot.Platform.Media;
using MediaPilot.Platform.Packaging;
using MediaPilot.Platform.Startup;
using MediaPilot.Platform.Theme;
using MediaPilot.Platform.Tray;
using MediaPilot.Platform.Volume;
using MediaPilot.UI.Services;
using MediaPilot.UI.ViewModels;
using MediaPilot.UI.Views;
using Microsoft.Extensions.Logging;

namespace MediaPilot.App;

/// <summary>
/// Composition root of the application.
/// </summary>
/// <remarks>
/// It is the only place where the concrete implementations are known: the
/// rest of the solution depends exclusively on the domain contracts.
/// </remarks>
public sealed class CompositionRoot : IDisposable
{
    private const int WmClose = 0x0010;
    private const int WmQueryEndSession = 0x0011;
    private const int WmSettingChange = 0x001A;
    private const string IconFolder = "Resources/Icons";

    /// <summary>
    /// Time the application waits before it shows the notice of the first run.
    /// </summary>
    /// <remarks>
    /// The notice appears once the program has settled: the icon is in the
    /// notification area and the shortcuts are registered.
    /// </remarks>
    private static readonly TimeSpan OnboardingNoticeDelay = TimeSpan.FromSeconds(2);

    /// <summary>Time the notice of the first run stays on screen.</summary>
    private static readonly TimeSpan OnboardingNoticeDuration = TimeSpan.FromSeconds(8);

    private readonly App _application;
    private readonly IReadOnlyList<string> _startupArguments;
    private readonly NativeMessageRouter _router = new();
    private readonly ThemeManager _themeManager = new();
    private readonly Dispatcher _dispatcher;

    private HwndSource? _messageWindow;
    private ILoggerFactory? _loggerFactory;
    private WindowsHotkeyService? _hotkeys;
    private TrayIconService? _tray;
    private WindowsVolumeController? _volume;
    private MediaSessionMonitor? _mediaSessions;
    private MediaCommandExecutor? _executor;
    private WindowsThemeService? _systemTheme;
    private NotificationPresenter? _notifications;
    private SingleInstanceGuard? _singleInstance;
    private DispatcherTimer? _onboardingTimer;
    private AppSettings _settings = new();
    private SettingsWindow? _settingsWindow;
    private AboutWindow? _aboutWindow;

    /// <summary>
    /// Initializes the composition root.
    /// </summary>
    /// <param name="application">Host application.</param>
    /// <param name="startupArguments">Arguments of the process.</param>
    public CompositionRoot(App application, IReadOnlyList<string> startupArguments)
    {
        ArgumentNullException.ThrowIfNull(application);
        ArgumentNullException.ThrowIfNull(startupArguments);
        _application = application;
        _startupArguments = startupArguments;
        _dispatcher = Dispatcher.CurrentDispatcher;
    }

    /// <summary>Diagnostic log of the application.</summary>
    public ILogger Log { get; private set; } = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

    /// <summary>
    /// Builds and starts every service.
    /// </summary>
    public void Start()
    {
        ConfigureDataRoot();
        AppPaths.EnsureCreated();

        _loggerFactory = LoggerFactory.Create(builder =>
            builder.AddProvider(new FileLoggerProvider(AppPaths.LogsDirectory)));

        Log = _loggerFactory.CreateLogger("MediaPilot");

        // Only one instance may run at a time: the second one tells the
        // running one that it is alive and leaves. The check comes before
        // anything else, because a second copy of the program would compete
        // for the same global shortcuts.
        _singleInstance = SingleInstanceGuard.TryAcquire();

        if (_singleInstance is null)
        {
            SingleInstanceGuard.NotifyRunningInstance();
            _application.Shutdown();
            return;
        }

        var settingsStore = new JsonSettingsStore(AppPaths.SettingsFile, _loggerFactory.CreateLogger<JsonSettingsStore>());
        _settings = settingsStore.Load();

        // The entry of the automatic start is registered by the installer, so
        // that the uninstaller can take it away with the program. The program
        // decides what to do with it when it starts.
        if (!ApplyStartupRegistration(settingsStore))
        {
            return;
        }

        _systemTheme = new WindowsThemeService();
        _themeManager.Apply(_settings.Theme, _systemTheme.IsDark);
        _systemTheme.ThemeChanged += OnSystemThemeChanged;

        _notifications = new NotificationPresenter();

        _messageWindow = CreateMessageWindow();
        _router.Register(HandleSecondInstance);

        _hotkeys = new WindowsHotkeyService(_messageWindow.Handle, _router);
        _tray = new TrayIconService(
            _messageWindow.Handle,
            _router,
            Path.Combine(AppContext.BaseDirectory, IconFolder, "active.ico"),
            Path.Combine(AppContext.BaseDirectory, IconFolder, "inactive.ico"),
            _loggerFactory.CreateLogger<TrayIconService>());

        _volume = new WindowsVolumeController();

        _mediaSessions = new MediaSessionMonitor(_loggerFactory.CreateLogger<MediaSessionMonitor>());
        var media = new WindowsMediaController(_mediaSessions, _loggerFactory.CreateLogger<WindowsMediaController>());

        _executor = new MediaCommandExecutor(media, _volume, _notifications)
        {
            ShowNotifications = _settings.ShowNotifications,
        };

        _hotkeys.CommandTriggered += (_, command) => _executor.Execute(command);

        _tray.OpenRequested += (_, _) => RunOnDispatcher(() => ShowSettings(settingsStore));
        _tray.AboutRequested += (_, _) => RunOnDispatcher(ShowAbout);
        _tray.HotkeysToggled += (_, _) => RunOnDispatcher(() => ToggleHotkeys(settingsStore));
        _tray.StartupToggled += (_, _) => RunOnDispatcher(() => ToggleStartup(settingsStore));
        _tray.ExitRequested += (_, _) => RunOnDispatcher(() => _application.Shutdown());

        _tray.SetTooltip(BuildTrayTooltip());
        _tray.SetState(_settings.HotkeysEnabled ? TrayIconState.Active : TrayIconState.Inactive);
        _tray.SetStartupEnabled(_settings.StartWithWindows);

        ApplyHotkeys();

        // The media session monitor connects asynchronously: the media session
        // API is a WinRT API and its request cannot block the user interface
        // thread. Until it answers, the application works without track
        // information.
        _ = _mediaSessions.StartAsync();

        if (!_settings.OnboardingCompleted)
        {
            ScheduleOnboardingNotice(settingsStore);
        }

        if (Log.IsEnabled(LogLevel.Information))
        {
            Log.LogInformation("MediaPilot started. Hotkeys enabled: {Enabled}.", _settings.HotkeysEnabled);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _onboardingTimer?.Stop();
        _executor?.Dispose();
        _hotkeys?.Dispose();
        _tray?.Dispose();
        _volume?.Dispose();
        _mediaSessions?.Dispose();
        _messageWindow?.Dispose();
        _singleInstance?.Dispose();
        _loggerFactory?.Dispose();

        GC.SuppressFinalize(this);
    }

    private HwndSource CreateMessageWindow()
    {
        var parameters = new HwndSourceParameters(SingleInstanceGuard.HostWindowTitle)
        {
            // The title of the window is the one that the second instance
            // looks for, so it is written explicitly.
            WindowName = SingleInstanceGuard.HostWindowTitle,
            Width = 0,
            Height = 0,
            PositionX = 0,
            PositionY = 0,
        };

        var source = new HwndSource(parameters);

        // The host window must not be visible nor appear in the taskbar: it
        // only exists to receive WM_HOTKEY and the tray icon messages.
        WindowVisibility.Hide(source.Handle);

        source.AddHook(OnWindowMessage);
        return source;
    }

    private IntPtr OnWindowMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmClose || msg == WmQueryEndSession)
        {
            // The installer asks the application to close before it replaces
            // or removes its files, and Windows asks it to close when the
            // session ends. The application has no state to save, so it just
            // leaves.
            RunOnDispatcher(() => _application.Shutdown());

            // The answer to WM_QUERYENDSESSION is left to the default window
            // procedure, which allows the session to end.
            handled = msg == WmClose;
            return IntPtr.Zero;
        }

        if (msg == WmSettingChange)
        {
            _systemTheme?.NotifyThemeChanged();
            handled = false;
            return IntPtr.Zero;
        }

        handled = _router.Dispatch(new NativeMessage(msg, wParam, lParam));
        return IntPtr.Zero;
    }

    private void OnSystemThemeChanged(object? sender, EventArgs e)
    {
        _themeManager.Apply(_settings.Theme, _systemTheme?.IsDark ?? false);
    }

    /// <summary>
    /// Tells the user that the program was already running.
    /// </summary>
    /// <remarks>
    /// A second instance of MediaPilot leaves as soon as it finds the running
    /// one, and the notice is the only trace that it leaves behind.
    /// </remarks>
    /// <param name="message">Message received from the host window.</param>
    /// <returns><see langword="true"/> if the message was handled.</returns>
    private bool HandleSecondInstance(NativeMessage message)
    {
        if (message.Message != SingleInstanceGuard.WmAppSecondInstance)
        {
            return false;
        }

        RunOnDispatcher(() => _notifications?.ShowMessage(
            Strings.Instance_Running_Title,
            Strings.Instance_Running_Message));

        return true;
    }

    /// <summary>
    /// Schedules the notice that explains where the program is.
    /// </summary>
    /// <remarks>
    /// The notice is shown once, the first time the program runs. It waits a
    /// couple of seconds so that it does not compete with the notification
    /// of a shortcut that the user presses right after the installation.
    /// </remarks>
    /// <param name="settingsStore">Store that keeps the settings.</param>
    private void ScheduleOnboardingNotice(JsonSettingsStore settingsStore)
    {
        _onboardingTimer = new DispatcherTimer(DispatcherPriority.Normal, _dispatcher)
        {
            Interval = OnboardingNoticeDelay,
        };

        _onboardingTimer.Tick += (_, _) => OnOnboardingNoticeTick(settingsStore);
        _onboardingTimer.Start();
    }

    /// <summary>
    /// Shows the notice of the first run and remembers that it was shown.
    /// </summary>
    /// <param name="settingsStore">Store that keeps the settings.</param>
    private void OnOnboardingNoticeTick(JsonSettingsStore settingsStore)
    {
        _onboardingTimer?.Stop();

        _notifications?.ShowMessage(
            Strings.Onboarding_Title,
            Strings.Onboarding_Message,
            OnboardingNoticeDuration);

        _settings = new AppSettings
        {
            HotkeysEnabled = _settings.HotkeysEnabled,
            ShowNotifications = _settings.ShowNotifications,
            StartWithWindows = _settings.StartWithWindows,
            Theme = _settings.Theme,
            OnboardingCompleted = true,
            Hotkeys = _settings.Hotkeys,
        };

        try
        {
            settingsStore.Save(_settings);
        }
        catch (Exception exception)
        {
            // The notice was shown anyway: if the flag cannot be stored, it
            // is shown again the next time, which is not a failure.
            Log.LogWarning(exception, "The state of the first run could not be stored.");
        }
    }

    private void ApplyHotkeys()
    {
        if (_hotkeys is null)
        {
            return;
        }

        _hotkeys.UnregisterAll();

        if (!_settings.HotkeysEnabled)
        {
            return;
        }

        var conflicts = new List<HotkeyGesture>();

        foreach (var binding in _settings.Hotkeys)
        {
            if (!_hotkeys.Register(binding.Gesture, binding.Command))
            {
                conflicts.Add(binding.Gesture);
                Log.LogWarning("Could not register the shortcut {Gesture}.", binding.Gesture);
            }
        }

        if (conflicts.Count > 0)
        {
            NotifyHotkeyConflicts(conflicts);
        }
    }

    /// <summary>
    /// Tells the user about the shortcuts that could not be registered.
    /// </summary>
    /// <remarks>
    /// A combination that Windows has already assigned does not fail in a
    /// visible way: the shortcut simply does nothing. Without this notice the
    /// user would press the combination without knowing that another program
    /// is behind it.
    /// </remarks>
    /// <param name="conflicts">Gestures that could not be registered.</param>
    private void NotifyHotkeyConflicts(IReadOnlyCollection<HotkeyGesture> conflicts)
    {
        var combinations = string.Join(", ", conflicts.Select(gesture => gesture.ToString()));

        _notifications?.ShowMessage(
            Strings.HotkeyConflict_Title,
            LocalizedFormat.Format(CultureInfo.CurrentCulture, Strings.HotkeyConflict_Message, combinations));
    }

    private void ToggleHotkeys(JsonSettingsStore settingsStore)
    {
        _settings = new AppSettings
        {
            HotkeysEnabled = !_settings.HotkeysEnabled,
            ShowNotifications = _settings.ShowNotifications,
            StartWithWindows = _settings.StartWithWindows,
            Theme = _settings.Theme,
            OnboardingCompleted = _settings.OnboardingCompleted,
            Hotkeys = _settings.Hotkeys,
        };

        settingsStore.Save(_settings);

        ApplyHotkeys();
        _tray?.SetState(_settings.HotkeysEnabled ? TrayIconState.Active : TrayIconState.Inactive);

        if (Log.IsEnabled(LogLevel.Information))
        {
            Log.LogInformation("Shortcuts {State}.", _settings.HotkeysEnabled ? "enabled" : "disabled");
        }
    }

    private void ToggleStartup(JsonSettingsStore settingsStore)
    {
        var desired = !_settings.StartWithWindows;
        var startup = StartupServiceFactory.Create(Environment.ProcessPath ?? string.Empty);

        if (desired)
        {
            if (!startup.TrySetEnabled(true))
            {
                _tray?.ShowNotification(Strings.App_Name, Strings.Startup_FailedMessage);
                return;
            }
        }
        else
        {
            startup.TrySetEnabled(false);
        }

        _settings = new AppSettings
        {
            HotkeysEnabled = _settings.HotkeysEnabled,
            ShowNotifications = _settings.ShowNotifications,
            StartWithWindows = desired,
            Theme = _settings.Theme,
            OnboardingCompleted = _settings.OnboardingCompleted,
            Hotkeys = _settings.Hotkeys,
        };

        settingsStore.Save(_settings);
        _tray?.SetStartupEnabled(desired);
    }

    /// <summary>
    /// Applies the setting of the automatic start to the entry of the
    /// registration.
    /// </summary>
    /// <remarks>
    /// The installer registers the program in the <c>Run</c> key of the user,
    /// because Windows Installer only removes the registry values that the
    /// package itself wrote, and the entry has to disappear with the program.
    /// The entry always mirrors the setting of the user.
    ///
    /// When the program is started by the entry that the installer wrote and
    /// the user has not enabled the automatic start, the entry is removed and
    /// the program ends: it does not stay in the notification area on its
    /// own.
    ///
    /// A program that runs with a package identity does not own the entry: the
    /// startup task belongs to the package and the user can turn it on and off
    /// in the settings of the system at any moment, so the setting follows
    /// the system instead of fighting it.
    /// </remarks>
    /// <param name="settingsStore">Store of the settings.</param>
    /// <returns>
    /// <see langword="false"/> when the program has to end without running.
    /// </returns>
    private bool ApplyStartupRegistration(JsonSettingsStore settingsStore)
    {
        var startup = StartupServiceFactory.Create(Environment.ProcessPath ?? string.Empty);
        var startedByInstaller = WindowsStartupService.IsInstallerStartup(_startupArguments);

        if (StartupPolicy.ShouldDisableAndExit(startedByInstaller, _settings.StartWithWindows))
        {
            startup.TrySetEnabled(false);
            _application.Shutdown();
            return false;
        }

        var systemEnabled = startup.IsEnabled;

        if (StartupPolicy.ShouldAdoptSystemState(PackageContext.IsPackaged, systemEnabled, _settings.StartWithWindows))
        {
            _settings = new AppSettings
            {
                HotkeysEnabled = _settings.HotkeysEnabled,
                ShowNotifications = _settings.ShowNotifications,
                StartWithWindows = systemEnabled,
                Theme = _settings.Theme,
                OnboardingCompleted = _settings.OnboardingCompleted,
                Hotkeys = _settings.Hotkeys,
            };

            settingsStore.Save(_settings);
            return true;
        }

        startup.TrySetEnabled(_settings.StartWithWindows);
        return true;
    }

    /// <summary>
    /// Moves the data of the application to the private folder of the package
    /// when the program runs with a package identity.
    /// </summary>
    /// <remarks>
    /// Windows keeps the data of a packaged program in a private folder of the
    /// package and removes it when the package is uninstalled. The program
    /// uses that folder on purpose: otherwise the data of the package and the
    /// data of the installer would live in the same place.
    /// </remarks>
    private static void ConfigureDataRoot()
    {
        var localCache = PackageContext.LocalCacheRoot;
        if (localCache is null)
        {
            return;
        }

        AppPaths.SetRoot(Path.Combine(localCache, AppPaths.FolderName));
    }

    /// <summary>
    /// Builds the text of the tooltip of the icon in the notification area.
    /// </summary>
    /// <remarks>
    /// It holds the name of the product and its version, so the user can tell
    /// which build is running without opening the about window.
    /// </remarks>
    /// <returns>The text of the tooltip.</returns>
    private static string BuildTrayTooltip() =>
        LocalizedFormat.Format(
            CultureInfo.CurrentCulture,
            Strings.Tray_TooltipFormat,
            Strings.App_Name,
            ProductVersion.Current);

    private void ShowSettings(ISettingsStore settingsStore)
    {
        if (_hotkeys is null)
        {
            return;
        }

        // The window is reused: opening it twice from the tray menu would
        // leave two copies of it on screen.
        if (_settingsWindow is not null)
        {
            if (_settingsWindow.IsVisible)
            {
                _settingsWindow.Activate();
                return;
            }

            _settingsWindow = null;
        }

        var viewModel = new SettingsViewModel(settingsStore, _hotkeys, StartupServiceFactory.Create(Environment.ProcessPath ?? string.Empty));

        // The settings that the application uses while it is running are
        // updated as soon as the user saves them.
        viewModel.Saved += (_, _) =>
        {
            if (_executor is not null)
            {
                _executor.ShowNotifications = viewModel.ShowNotifications;
            }
        };

        var window = new SettingsWindow(viewModel);
        window.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow = window;
        window.Show();
        window.Activate();
    }

    private void ShowAbout()
    {
        if (_aboutWindow is not null)
        {
            if (_aboutWindow.IsVisible)
            {
                _aboutWindow.Activate();
                return;
            }

            _aboutWindow = null;
        }

        var window = new AboutWindow();
        window.Closed += (_, _) => _aboutWindow = null;
        _aboutWindow = window;
        window.Show();
        window.Activate();
    }

    /// <summary>
    /// Runs an action on the user interface dispatcher.
    /// </summary>
    /// <remarks>
    /// The tray commands are raised from a window procedure, that is, from
    /// inside a native callback: an exception that escapes it terminates the
    /// process with a fatal error. The work is deferred to the dispatcher,
    /// where a failure is logged instead of killing the application.
    /// </remarks>
    /// <param name="action">Action to run.</param>
    private void RunOnDispatcher(Action action)
    {
        _dispatcher.BeginInvoke(new Action(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                Log.LogCritical(exception, "The command could not be executed.");
            }
        }));
    }
}
