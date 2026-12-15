using Microsoft.Windows.AppLifecycle;

namespace GrannyView.Services;

/// <summary>
/// Recognises launches by Windows AutoPlay: a memory card (content event ShowPicturesOnArrival, which
/// starts us with <see cref="Argument"/>) or a camera (device event WPD\ImageSourceAutoPlay).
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
