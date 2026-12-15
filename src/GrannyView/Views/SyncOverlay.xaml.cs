using System.Diagnostics;
using GrannyView.Core.Sync;
using GrannyView.Services;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace GrannyView.Views;

/// <summary>Blurs the screen and shows copy progress, then the result (design §6.6).</summary>
public sealed partial class SyncOverlay : UserControl
{
    private CancellationTokenSource? _cts;
    private ImportSession? _session;
    private SyncResult? _result;
    private readonly Stopwatch _clock = new();

    public SyncOverlay() => InitializeComponent();

    public bool IsRunning => _cts is not null;

    public async Task RunAsync(ImportSession session)
    {
        if (IsRunning) return;
        var app = App.Current;
        var loc = app.Localization;
        _session = session;
        _result = null;
        ShowRunning();

        var selected = session.Catalog.Selected;
        UpdateProgress(new SyncProgress(0, selected.Count, 0, selected.Sum(p => p.SizeBytes), null));
        _cts = new CancellationTokenSource();
        _clock.Restart();
        try
        {
            _result = await app.Sync.SyncAsync(session.Source, selected, app.Settings.SyncFolder,
                new Progress<SyncProgress>(UpdateProgress), _cts.Token);
        }
        catch (Exception ex)
        {
            // Whatever happens, the overlay must reach the result panel.
            CrashLog.Write(ex);
            _result = new SyncResult(SyncOutcome.Failed, 0, [], app.Settings.SyncFolder);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            _clock.Stop();
        }

        if (_result.Outcome == SyncOutcome.Completed && _result.Skipped.Count == 0 && !app.Settings.ShowSyncComplete)
        {
            Hide();
            app.FinishSession();
            return;
        }
        ShowDone(_result, loc);
    }

    private void ShowRunning()
    {
        RunningPanel.Visibility = Visibility.Visible;
        DonePanel.Visibility = Visibility.Collapsed;
        StopButton.IsEnabled = true;
        CurrentThumb.Source = null;
        CurrentName.Text = SizeText.Text = TimeText.Text = "";
        Visibility = Visibility.Visible;
    }

    private void UpdateProgress(SyncProgress p)
    {
        var loc = App.Current.Localization;
        CountText.Text = loc.Format("Sync_Progress", Math.Min(p.Done + 1, Math.Max(p.Total, 1)), p.Total);
        Bar.Value = p.BytesTotal > 0 ? (double)p.BytesDone / p.BytesTotal : (p.Total > 0 ? (double)p.Done / p.Total : 0);
        SizeText.Text = loc.Format("Sync_Size", ToMb(p.BytesDone), ToMb(p.BytesTotal));

        var seconds = _clock.Elapsed.TotalSeconds;
        if (seconds > 3 && p.BytesDone > 0)
        {
            var remaining = (p.BytesTotal - p.BytesDone) / (p.BytesDone / seconds);
            TimeText.Text = remaining < 60 ? loc.Get("Sync_TimeLeftUnderMinute")
                                           : loc.Format("Sync_TimeLeft", Math.Ceiling(remaining / 60));
        }

        if (p.Current is { } photo)
        {
            CurrentName.Text = photo.FileName;
            CurrentThumb.Source = _session?.Thumbnails.GetValueOrDefault(photo.Id);
        }
    }

    private static string ToMb(long bytes) => (bytes / 1024d / 1024d).ToString("0", App.Current.Localization.Culture);

    private void ShowDone(SyncResult r, LocalizationService loc)
    {
        RunningPanel.Visibility = Visibility.Collapsed;
        DonePanel.Visibility = Visibility.Visible;
        OpenFolderButton.Visibility = r.Saved > 0 ? Visibility.Visible : Visibility.Collapsed;

        (DoneTitle.Text, DoneMessage.Text) = r.Outcome switch
        {
            SyncOutcome.SourceLost => (loc.Get("Sync_SourceLostTitle"), loc.Format("Sync_SourceLost", r.Saved)),
            SyncOutcome.DestinationUnavailable => (loc.Get("Sync_ProblemTitle"), loc.Format("Sync_NoDestination", App.Current.Settings.SyncFolder)),
            SyncOutcome.Cancelled => (loc.Get("Sync_StoppedTitle"), loc.Format("Sync_Stopped", r.Saved)),
            SyncOutcome.Failed => (loc.Get("Sync_ProblemTitle"), loc.Format("Sync_Failed", r.Saved)),
            _ => (loc.Format("Sync_Done_" + Core.Text.PluralRules.For(r.Saved), r.Saved), loc.Get("Sync_DoneHint")),
        };

        if (r.Skipped.Count > 0)
        {
            SkippedList.Text = loc.Format("Sync_Skipped", r.Skipped.Count) + Environment.NewLine +
                               string.Join(Environment.NewLine, r.Skipped.Select(s => "• " + s.Photo.FileName));
            SkippedScroll.Visibility = Visibility.Visible;
        }
        else
        {
            SkippedScroll.Visibility = Visibility.Collapsed;
        }
    }

    private void OnStop(object sender, RoutedEventArgs e)
    {
        StopButton.IsEnabled = false;
        _cts?.Cancel();
    }

    private async void OnOpenFolder(object sender, RoutedEventArgs e)
    {
        if (_result is null) return;
        await Windows.System.Launcher.LaunchFolderPathAsync(_result.DestinationFolder);
    }

    private void OnClose(object sender, RoutedEventArgs e)
    {
        Hide();
        // A missing save folder leaves the photos on screen so the folder can be fixed in Settings.
        if (_result?.Outcome != SyncOutcome.DestinationUnavailable) App.Current.FinishSession();
    }

    private void Hide() => Visibility = Visibility.Collapsed;
}
