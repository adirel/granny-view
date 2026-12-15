using Microsoft.Windows.AppLifecycle;

namespace GrannyView.Services;

/// <summary>
/// Recognises launches by Windows AutoPlay for a memory card (content event ShowPicturesOnArrival, which
/// starts us with <see cref="Argument"/>). Cameras are not registered: Windows rejects the
/// windows.autoPlayDevice extension for full-trust apps (install fails with 0x80070032), so the
/// always-running device watcher handles them.
/// </summary>
public static class AutoPlay
{
    public const string Argument = "--autoplay";

    public static bool IsAutoPlay(AppActivationArguments args) => args.Kind switch
    {
        ExtendedActivationKind.Device => true,
        ExtendedActivationKind.Launch => args.Data is Windows.ApplicationModel.Activation.ILaunchActivatedEventArgs l
                                         && (l.Arguments ?? "").Contains(Argument, StringComparison.OrdinalIgnoreCase),
        _ => false,
    };
}
