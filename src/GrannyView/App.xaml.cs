using CommunityToolkit.Mvvm.Input;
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
    public bool IsExiting { get; private set; }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        try { Launch(); }
        catch (Exception ex) { CrashLog.Write(ex); throw; }
    }

    private void Launch()
    {
        _dispatcher = DispatcherQueue.GetForCurrentThread();
        Localization.Apply("he");
        Localization.LanguageChanged += (_, _) => RebuildUi();
        CreateTray();

        var kind = AppInstance.GetCurrent().GetActivatedEventArgs().Kind;
        if (kind != ExtendedActivationKind.StartupTask) ShowMainWindow();
    }

    /// <summary>Called when a second launch is redirected to this instance.</summary>
    public void OnRedirectedActivation() => _dispatcher?.TryEnqueue(ShowMainWindow);

    public MainWindow EnsureWindow()
    {
        if (_window is null)
        {
            _window = new MainWindow();
            _window.Frame.Navigate(typeof(HomePage));
        }
        return _window;
    }

    public void ShowMainWindow() => EnsureWindow().BringToFront();

    public void ShowSettings()
    {
        // The settings page arrives in Task 12; until then open the main window.
        ShowMainWindow();
    }

    public void ShowTrayMessage(string title, string message) => _tray?.ShowNotification(title, message);

    public void ExitApp()
    {
        IsExiting = true;
        _tray?.Dispose();
        _window?.Close();
        base.Exit();
    }

    private void CreateTray()
    {
        _tray?.Dispose();
        var menu = new MenuFlyout();
        menu.Items.Add(new MenuFlyoutItem { Text = Localization.Get("Tray_Open"), Command = new RelayCommand(ShowMainWindow) });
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
            LeftClickCommand = new RelayCommand(ShowMainWindow),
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
