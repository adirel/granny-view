using System.Numerics;
using GrannyView.Core.Editing;
using Microsoft.Graphics.Canvas;
using Microsoft.Graphics.Canvas.Effects;
using Windows.Foundation;

namespace GrannyView.Services;

/// <summary>The Win2D effect chain shared by the live preview and the full-size render (design §6.5).</summary>
public static class EditEffects
{
    // Rec. 709 luminance weights for the saturation matrix.
    private const float Lr = 0.2126f, Lg = 0.7152f, Lb = 0.0722f;

    public static (ICanvasImage Image, Size Size) Build(ICanvasImage source, Size size, EditRecipe recipe)
    {
        var p = EffectParameters.From(recipe);
        ICanvasImage image = source;

        image = new ExposureEffect { Source = image, Exposure = p.Exposure };
        image = new ContrastEffect { Source = image, Contrast = p.Contrast };
        image = new TemperatureAndTintEffect { Source = image, Temperature = p.Temperature };
        // Saturation (0..2, so it can also boost colours) and brightness in one clamped colour matrix.
        image = new ColorMatrixEffect { Source = image, ColorMatrix = SaturationAndBrightness(p.Saturation, p.BrightnessOffset), ClampOutput = true };

        if (p.RotationDegrees == 0) return (image, size);

        var radians = (float)(p.RotationDegrees * Math.PI / 180);
        var w = (float)size.Width;
        var h = (float)size.Height;
        var rotated = p.RotationDegrees % 180 == 0 ? new Size(w, h) : new Size(h, w);
        var matrix = Matrix3x2.CreateTranslation(-w / 2, -h / 2)
                     * Matrix3x2.CreateRotation(radians)
                     * Matrix3x2.CreateTranslation((float)rotated.Width / 2, (float)rotated.Height / 2);
        return (new Transform2DEffect { Source = image, TransformMatrix = matrix }, rotated);
    }

    private static Matrix5x4 SaturationAndBrightness(float s, float offset)
    {
        float a = 1 - s;
        return new Matrix5x4
        {
            M11 = a * Lr + s, M12 = a * Lr,     M13 = a * Lr,     M14 = 0,
            M21 = a * Lg,     M22 = a * Lg + s, M23 = a * Lg,     M24 = 0,
            M31 = a * Lb,     M32 = a * Lb,     M33 = a * Lb + s, M34 = 0,
            M41 = 0,          M42 = 0,          M43 = 0,          M44 = 1,
            M51 = offset,     M52 = offset,     M53 = offset,     M54 = 0,
        };
    }
}
