using GrannyView.Core.Sources;
using Microsoft.UI.Dispatching;
using Windows.Devices.Enumeration;
using Windows.Devices.Portable;

namespace GrannyView.Services;

/// <summary>Watches for cameras, phones and removable drives being plugged in (design §6.2).</summary>
public sealed class DeviceMonitor : IDisposable
{
    // WPD interface class: cameras and phones (MTP/PTP).
    private const string WpdSelector =
        "System.Devices.InterfaceClassGuid:=\"{6AC27878-A6FA-4155-BA85-F98F491D4F33}\" AND System.Devices.InterfaceEnabled:=System.StructuredQueryType.Boolean#True";

    private static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(2);

    // Built-in card readers often raise no device event when a card is pushed in (the reader is already
    // there; only its media changes), so the drive list is also checked every two seconds.
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private readonly ChangeDetector _cards = new();
    private DispatcherQueueTimer? _poll;
    private int _polling;

    private readonly SourceResolver _resolver;
    private readonly DispatcherQueue _dispatcher;
    private readonly List<DeviceWatcher> _watchers = new();
    private DispatcherQueueTimer? _debounce;
    private int _ready;
    private Func<bool>? _rescanAllIf;

    public DeviceMonitor(SourceResolver resolver, DispatcherQueue dispatcher)
    {
        _resolver = resolver;
        _dispatcher = dispatcher;
    }

    /// <summary>Raised on the UI thread with the sources that just arrived.</summary>
    public event EventHandler<IReadOnlyList<IImportSource>>? SourcesArrived;

    /// <param name="includePresent">
    /// False at a normal start (cards already in the PC are ignored); true when AutoPlay launched us for a card.
    /// </param>
    public async Task StartAsync(bool includePresent = false)
    {
        if (!includePresent) await _resolver.PrimeAsync();
        foreach (var selector in new[] { WpdSelector, StorageDevice.GetDeviceSelector() })
        {
            var w = DeviceInformation.CreateWatcher(selector);
            w.Added += (_, d) =>
            {
                if (Volatile.Read(ref _ready) != _watchers.Count) return;
                DetectionLog.Note($"device added: {d.Name}");
                Schedule();
            };
            // All three handlers are required, or Added stops firing after the first enumeration.
            w.Updated += (_, _) => { };
            // A removal is resolved too, so the same card counts as new when it is plugged back in.
            w.Removed += (_, _) => { if (Volatile.Read(ref _ready) == _watchers.Count) Schedule(); };
            w.EnumerationCompleted += (_, _) => Interlocked.Increment(ref _ready);
            _watchers.Add(w);
        }
        foreach (var w in _watchers) w.Start();
        StartDrivePoll();
        if (includePresent) Schedule();
    }

    private void StartDrivePoll() => _dispatcher.TryEnqueue(() =>
    {
        _poll = _dispatcher.CreateTimer();
        _poll.Interval = PollInterval;
        _poll.IsRepeating = true;
        _poll.Tick += async (_, _) =>
        {
            if (Interlocked.Exchange(ref _polling, 1) == 1) return; // a slow drive is still being checked
            try
            {
                var cards = await Task.Run(SourceResolver.PhotoCardDrives);
                if (_cards.HasChanged(cards))
                {
                    DetectionLog.Note($"photo cards now: [{string.Join(", ", cards)}]");
                    Schedule();
                }
            }
            catch (Exception ex) { CrashLog.Write(ex); }
            finally { Volatile.Write(ref _polling, 0); }
        };
        _poll.Start();
    });

    /// <summary>
    /// AutoPlay reported a card while we were already running. After the usual settle delay, if
    /// <paramref name="stillNeeded"/> says nothing is on screen for it, look at every connected source again.
    /// </summary>
    public void RescanAll(Func<bool> stillNeeded)
    {
        _rescanAllIf = stillNeeded;
        Schedule();
    }

    private void Schedule() => _dispatcher.TryEnqueue(() =>
    {
        _debounce ??= CreateTimer();
        _debounce.Stop();
        _debounce.Start();
    });

    private DispatcherQueueTimer CreateTimer()
    {
        var t = _dispatcher.CreateTimer();
        t.Interval = SettleDelay;
        t.IsRepeating = false;
        t.Tick += async (_, _) =>
        {
            try
            {
                if (Interlocked.Exchange(ref _rescanAllIf, null) is { } stillNeeded && stillNeeded()) _resolver.ForgetSeen();
                var sources = await _resolver.ResolveNewAsync();
                if (sources.Count > 0) SourcesArrived?.Invoke(this, sources);
            }
            catch (Exception ex) { CrashLog.Write(ex); }
        };
        return t;
    }

    public void Dispose()
    {
        _poll?.Stop();
        foreach (var w in _watchers)
            if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop();
        _watchers.Clear();
    }
}
