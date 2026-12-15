using Windows.ApplicationModel;

namespace GrannyView.Services;

/// <summary>Start-with-Windows through the MSIX startup task declared in Package.appxmanifest.</summary>
public sealed class StartupService
{
    private const string TaskId = "GrannyViewStartup";

    public async Task<bool> IsEnabledAsync()
    {
        var task = await StartupTask.GetAsync(TaskId);
        return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
    }

    public async Task SetEnabledAsync(bool enabled)
    {
        var task = await StartupTask.GetAsync(TaskId);
        if (enabled) await task.RequestEnableAsync();
        else task.Disable();
    }
}
