namespace GrannyView.Core.Sources;

/// <summary>Tells whether a polled set of ids differs from the previous poll (the first poll sets the baseline).</summary>
public sealed class ChangeDetector
{
    private HashSet<string>? _last;

    public bool HasChanged(IEnumerable<string> current)
    {
        var now = new HashSet<string>(current, StringComparer.OrdinalIgnoreCase);
        var changed = _last is not null && !_last.SetEquals(now);
        _last = now;
        return changed;
    }
}
