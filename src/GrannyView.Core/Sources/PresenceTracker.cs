namespace GrannyView.Core.Sources;

/// <summary>
/// Remembers which sources (drives, devices) are connected and reports the ones that just arrived.
/// A source that disappears is forgotten, so putting the same card back in counts as a new arrival.
/// </summary>
public sealed class PresenceTracker
{
    private readonly HashSet<string> _present = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Marks what is connected now as already seen (it will not be reported until re-inserted).</summary>
    public void Prime(IEnumerable<string> current)
    {
        _present.Clear();
        _present.UnionWith(current);
    }

    /// <summary>Records the current set and returns the items that were not present last time.</summary>
    public IReadOnlyList<string> Update(IEnumerable<string> current)
    {
        var now = current.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var arrived = now.Where(id => !_present.Contains(id)).ToList();
        _present.Clear();
        _present.UnionWith(now);
        return arrived;
    }

    /// <summary>Treats everything as unseen, so the next <see cref="Update"/> reports all of it.</summary>
    public void Forget() => _present.Clear();
}
