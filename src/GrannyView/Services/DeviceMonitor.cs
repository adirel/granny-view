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

    private readonly SourceResolver _resolver;
    private readonly DispatcherQueue _dispatcher;
    private readonly List<DeviceWatcher> _watchers = new();
    private DispatcherQueueTimer? _debounce;
    private int _ready;

    public DeviceMonitor(SourceResolver resolver, DispatcherQueue dispatcher)
    {
        _resolver = resolver;
        _dispatcher = dispatcher;
    }

    /// <summary>Raised on the UI thread with the sources that just arrived.</summary>
    public event EventHandler<IReadOnlyList<IImportSource>>? SourcesArrived;

    public async Task StartAsync()
    {
        await _resolver.PrimeAsync();
        foreach (var selector in new[] { WpdSelector, StorageDevice.GetDeviceSelector() })
        {
            var w = DeviceInformation.CreateWatcher(selector);
            w.Added += (_, _) => { if (Volatile.Read(ref _ready) == _watchers.Count) Schedule(); };
            // All three handlers are required, or Added stops firing after the first enumeration.
            w.Updated += (_, _) => { };
            w.Removed += (_, _) => { };
            w.EnumerationCompleted += (_, _) => Interlocked.Increment(ref _ready);
            _watchers.Add(w);
        }
        foreach (var w in _watchers) w.Start();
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
                var sources = await _resolver.ResolveNewAsync();
                if (sources.Count > 0) SourcesArrived?.Invoke(this, sources);
            }
            catch (Exception ex) { CrashLog.Write(ex); }
        };
        return t;
    }

    public void Dispose()
    {
        foreach (var w in _watchers)
            if (w.Status is DeviceWatcherStatus.Started or DeviceWatcherStatus.EnumerationCompleted) w.Stop();
        _watchers.Clear();
    }
}
