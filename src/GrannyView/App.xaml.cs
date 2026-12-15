using CommunityToolkit.Mvvm.Input;
using GrannyView.Core.Editing;
using GrannyView.Core.History;
using GrannyView.Core.Photos;
using GrannyView.Core.Settings;
using GrannyView.Core.Sources;
using GrannyView.Core.Sync;
using GrannyView.Services;
using GrannyView.Views;
using H.NotifyIcon;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Windows.AppLifecycle;

namespace GrannyView;

public partial class App : Application
{
    private MainWindow? _window;
    private TaskbarIcon? _tray;
    private DispatcherQueue? _dispatcher;
    private DeviceMonitor? _devices;
    private readonly Queue<ImportSession> _waiting = new();

    public App()
    {
        InitializeComponent();
        DispatcherShutdownMode = DispatcherShutdownMode.OnExplicitShutdown;
        UnhandledException += (_, e) => CrashLog.Write(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => CrashLog.Write(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => { CrashLog.Write(e.Exception); e.SetObserved(); };
    }

    public static new App Current => (App)Application.Current;

    public LocalizationService Localization { get; } = new();
    public StartupService Startup { get; } = new();
    public SettingsService SettingsStore { get; } = new(AppPaths.SettingsJson, () => AppPaths.Pictures,
        () => Windows.Globalization.ApplicationLanguages.Languages.FirstOrDefault() ?? "he-IL");
    public AppSettings Settings { get; private set; } = null!;
    public ImportHistory History { get; private set; } = null!;
    public IEditRenderer Renderer { get; private set; } = null!;
    public SyncService Sync { get; private set; } = null!;
    public bool IsExiting { get; private set; }

    /// <summary>The card currently shown in the grid, if any.</summary>
    public ImportSession? CurrentSession { get; private set; }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try { Launch(); }
        catch (Exception ex) { CrashLog.Write(ex); throw; }
    }

    private void Launch()
    {
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        CleanPreviewFolder();
        Settings = SettingsStore.Load();
        History = new ImportHistory(AppPaths.HistoryDb);
        Renderer = new Win2DEditRenderer();
        Sync = new SyncService(History, Renderer, () => DateTime.Now);

        Localization.Apply(Settings.Language);
        Localization.LanguageChanged += (_, _) => RebuildUi();
        CreateTray();

        var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
        var byAutoPlay = AutoPlay.IsAutoPlay(activation);

        _devices = new DeviceMonitor(new SourceResolver(), _dispatcher);
        _devices.SourcesArrived += async (_, sources) => await OnSourcesArrivedAsync(sources);
        // Started by Windows at sign-in: a card left in the reader is ignored. Opened by the user or by
        // AutoPlay: the card may already be in, so look at it right away.
        _ = _devices.StartAsync(includePresent: byAutoPlay || activation.Kind != ExtendedActivationKind.StartupTask);

        if (activation.Kind != ExtendedActivationKind.StartupTask) ShowMainWindow();
    }

    /// <summary>Called when a second launch (Start menu, AutoPlay) is redirected to this instance.</summary>
    public void OnRedirectedActivation(AppActivationArguments args) => _dispatcher?.TryEnqueue(OpenByUser);

    /// <summary>
    /// The user (Start menu, tray, AutoPlay) asked for the window. If nothing is on screen, look at every
    /// connected card again: it may have been in the PC since start-up, or a plug-in event was missed.
    /// </summary>
    public void OpenByUser()
    {
        ShowMainWindow();
        _devices?.RescanAll(() => CurrentSession is null && _waiting.Count == 0 && !(_window?.Overlay.IsRunning ?? false));
    }

    /// <summary>Edit previews are temporary copies; remove any left from earlier runs.</summary>
    private static void CleanPreviewFolder()
    {
        try { Directory.Delete(AppPaths.PreviewFolder, recursive: true); }
        catch (DirectoryNotFoundException) { }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ---- Windows & navigation ---------------------------------------------------------------

    public MainWindow EnsureWindow()
    {
        if (_window is null)
        {
            _window = new MainWindow();
            NavigateHome();
        }
        return _window;
    }

    public void ShowMainWindow()
    {
        var window = EnsureWindow();
        if (CurrentSession is null && _waiting.Count > 0 && !window.Overlay.IsRunning) ShowSession(_waiting.Dequeue());
        window.BringToFront();
    }

    public void ShowSettings()
    {
        var window = EnsureWindow();
        if (window.Frame.CurrentSourcePageType != typeof(SettingsPage)) window.Frame.Navigate(typeof(SettingsPage));
        window.BringToFront();
    }

    public void CloseSettings()
    {
        var frame = EnsureWindow().Frame;
        if (frame.CanGoBack) frame.GoBack();
        else if (CurrentSession is not null) ShowSession(CurrentSession);
        else NavigateHome();
    }

    public void OpenEditor(ImportSession session, PhotoItem photo) =>
        EnsureWindow().Frame.Navigate(typeof(EditPage), new EditPage.Args(session, photo));

    public void CloseEditor(ImportSession session)
    {
        var frame = EnsureWindow().Frame;
        if (frame.CanGoBack) frame.GoBack();
        else ShowSession(session);
    }

    public async void StartSync(ImportSession session)
    {
        try { await EnsureWindow().Overlay.RunAsync(session); }
        catch (Exception ex) { CrashLog.Write(ex); }
    }

    private void NavigateHome()
    {
        _window!.Frame.Navigate(typeof(HomePage));
        _window.Frame.BackStack.Clear();
    }

    private void ShowSession(ImportSession session)
    {
        // A queued card may have been synced meanwhile: show only what is still new.
        var fresh = Sync.OnlyNew(session.Catalog.All);
        if (fresh.Count != session.Catalog.All.Count)
        {
            if (fresh.Count == 0) { FinishSession(); return; }
            session = new ImportSession(session.Source, new PhotoCatalog(fresh));
        }
        CurrentSession = session;
        EnsureWindow().Frame.Navigate(typeof(PhotoGridPage), session);
        _window!.Frame.BackStack.Clear();
    }

    /// <summary>After a sync (or when a card is done): show the next waiting card, or go home and hide.</summary>
    public void FinishSession()
    {
        CurrentSession = null;
        if (_waiting.Count > 0) { ShowSession(_waiting.Dequeue()); return; }
        if (_window is null) return;
        NavigateHome();
        _window.AppWindow.Hide();
    }

    // ---- Card / camera arrival (design §6.2) -----------------------------------------------

    private async Task OnSourcesArrivedAsync(IReadOnlyList<IImportSource> sources)
    {
        foreach (var source in sources)
        {
            IReadOnlyList<PhotoItem> fresh;
            var scanHome = BeginScanning(source);
            var started = DateTime.Now;
            try
            {
                // Progress<int> reports back on the UI thread (the app's synchronization context).
                var found = new Progress<int>(n => scanHome?.UpdateScanning(Localization.Format("Home_ScanningCount", n)));
                var all = await source.FindPhotosAsync(CancellationToken.None, found);
                fresh = Sync.OnlyNew(all);
                DetectionLog.Note($"{source.DisplayName}: scanned {all.Count} photos in {(DateTime.Now - started).TotalSeconds:0.0}s");
            }
            catch (SourceDisconnectedException) { scanHome?.HideStatus(); continue; }
            catch (Exception ex)
            {
                CrashLog.Write(ex);
                DetectionLog.Note($"{source.DisplayName}: scan failed: {ex.GetType().Name}: {ex.Message}");
                scanHome?.HideStatus();
                continue;
            }
            scanHome?.HideStatus();

            DetectionLog.Note($"{source.DisplayName}: {fresh.Count} new photos");
            if (fresh.Count == 0)
            {
                var text = Localization.Format("Toast_NoNewPhotos", source.DisplayName);
                // If the window is open on the home screen, say it there too: the tray message is easy to miss.
                if (_window is { IsShown: true } && _window.Frame.Content is HomePage home) home.ShowStatus(text);
                else ShowTrayMessage(Localization.Get("App_Title"), text);
                continue;
            }

            var session = new ImportSession(source, new PhotoCatalog(fresh));
            var screenFree = CurrentSession is null && !(_window?.Overlay.IsRunning ?? false);
            if (Settings.AutoSync && screenFree)
            {
                ShowSession(session);
                ShowMainWindow();
                StartSync(session);
            }
            else if (Settings.AutoOpenOnConnect || Settings.AutoSync)
            {
                Enqueue(session);
                ShowMainWindow();
            }
            else
            {
                _waiting.Enqueue(session);
                ShowTrayMessage(Localization.Get("App_Title"),
                    Localization.Format("Toast_NewPhotos", fresh.Count, source.DisplayName));
            }
        }
    }

    private void Enqueue(ImportSession session)
    {
        if (CurrentSession is null) ShowSession(session);
        else _waiting.Enqueue(session);
    }

    // ---- Settings ---------------------------------------------------------------------------

    public void UpdateSettings(AppSettings updated)
    {
        var languageChanged = updated.Language != Settings.Language;
        Settings = updated;
        SettingsStore.Save(updated);
        if (languageChanged) Localization.Apply(updated.Language);
    }

    // ---- Tray -------------------------------------------------------------------------------

    /// <summary>
    /// Shows "Looking for photos on …" on the home screen while a card is scanned (opening the window first
    /// if the user wants it opened on connect). Returns null when the screen is busy with something else.
    /// </summary>
    private HomePage? BeginScanning(IImportSource source)
    {
        var wantsWindow = Settings.AutoOpenOnConnect || Settings.AutoSync;
        if (CurrentSession is not null || (_window?.Overlay.IsRunning ?? false)) return null;
        if (!wantsWindow && !(_window?.IsShown ?? false)) return null;
        var window = EnsureWindow();
        if (window.Frame.Content is not HomePage) NavigateHome();
        window.BringToFront();
        var home = window.Frame.Content as HomePage;
        home?.ShowScanning(Localization.Format("Home_Scanning", source.DisplayName));
        return home;
    }

    public void ShowTrayMessage(string title, string message) => _tray?.ShowNotification(title, message);

    public void ExitApp()
    {
        IsExiting = true;
        _devices?.Dispose();
        _tray?.Dispose();
        _window?.Close();
        History?.Dispose();
        Exit();
    }

    private void CreateTray()
    {
        _tray?.Dispose();
        var menu = new MenuFlyout();
        menu.Items.Add(new MenuFlyoutItem { Text = Localization.Get("Tray_Open"), Command = new RelayCommand(OpenByUser) });
        menu.Items.Add(new MenuFlyoutItem { Text = Localization.Get("Tray_Settings"), Command = new RelayCommand(ShowSettings) });
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(new MenuFlyoutItem { Text = Localization.Get("Tray_Exit"), Command = new RelayCommand(ExitApp) });

        _tray = new TaskbarIcon
        {
            ToolTipText = Localization.Get("App_Title"),
            IconSource = new BitmapImage(new Uri("ms-appx:///Assets/AppIcon.ico")),
            ContextMenuMode = ContextMenuMode.SecondWindow,
            ContextFlyout = menu,
            NoLeftClickDelay = true,
            LeftClickCommand = new RelayCommand(OpenByUser),
        };
        _tray.ForceCreate();
    }

    /// <summary>After a language switch: rebuild the tray menu and reload the visible page.</summary>
    private void RebuildUi()
    {
        if (_dispatcher is null) return;
        CreateTray();
        if (_window is null) return;
        _window.ApplyLanguage();
        var page = _window.Frame.CurrentSourcePageType ?? typeof(HomePage);
        var param = (_window.Frame.Content as FrameworkElement)?.Tag;
        _window.Frame.Navigate(page, param);
        _window.Frame.BackStack.Clear();
    }
}
