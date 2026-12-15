using Microsoft.Graphics.Canvas.Effects;
using Microsoft.UI.Composition;
using Microsoft.UI.Xaml.Media;

namespace GrannyView.Views;

/// <summary>Blurs whatever is drawn behind the element it fills (the sync overlay, design §6.6).</summary>
public sealed partial class BackdropBlurBrush : XamlCompositionBrushBase
{
    public double BlurAmount { get; set; } = 20;

    protected override void OnConnected()
    {
        if (CompositionBrush is not null) return;
        var compositor = Microsoft.UI.Xaml.Media.CompositionTarget.GetCompositorForCurrentThread();
        var blur = new GaussianBlurEffect
        {
            Name = "Blur",
            BlurAmount = (float)BlurAmount,
            BorderMode = EffectBorderMode.Hard,
            Source = new CompositionEffectSourceParameter("backdrop"),
        };
        var brush = compositor.CreateEffectFactory(blur).CreateBrush();
        brush.SetSourceParameter("backdrop", compositor.CreateBackdropBrush());
        CompositionBrush = brush;
    }

    protected override void OnDisconnected()
    {
        CompositionBrush?.Dispose();
        CompositionBrush = null;
    }
}
