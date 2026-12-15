namespace GrannyView.Core.Settings;

/// <summary>Everything the ⚙ screen can change (design §6.7).</summary>
public sealed record AppSettings(
    string SyncFolder,
    string Language,
    bool StartWithWindows = true,
    bool AutoOpenOnConnect = true,
    bool AutoSync = false,
    bool ShowSyncComplete = true);
