using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;

namespace GrannyView.Views;

public sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1180, 800));
        if (AppWindow.Presenter is OverlappedPresenter p) { p.PreferredMinimumWidth = 720; p.PreferredMinimumHeight = 560; }
        CenterOnScreen();

        // Closing the window only hides it: the app keeps living in the tray.
        AppWindow.Closing += (_, e) =>
        {
            if (App.Current.IsExiting) return;
            e.Cancel = true;
            AppWindow.Hide();
        };
        ApplyLanguage();
    }

    public Microsoft.UI.Xaml.Controls.Frame Frame => RootFrame;

    public SyncOverlay Overlay => SyncLayer;

    /// <summary>Title and right-to-left follow the current language.</summary>
    public void ApplyLanguage()
    {
        var loc = App.Current.Localization;
        Title = loc.Get("App_Title");
        Root.FlowDirection = loc.FlowDirection;
        Root.Language = loc.Language == "he" ? "he-IL" : "en-US";
    }

    private void CenterOnScreen()
    {
        var area = DisplayArea.GetFromWindowId(AppWindow.Id, DisplayAreaFallback.Primary).WorkArea;
        AppWindow.Move(new Windows.Graphics.PointInt32(
            area.X + (area.Width - AppWindow.Size.Width) / 2,
            area.Y + (area.Height - AppWindow.Size.Height) / 2));
    }

    public bool IsShown => AppWindow.IsVisible;

    public void BringToFront()
    {
        AppWindow.Show();
        if (AppWindow.Presenter is OverlappedPresenter p && p.State == OverlappedPresenterState.Minimized) p.Restore();
        Activate();
    }
}
