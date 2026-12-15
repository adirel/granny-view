namespace GrannyView.Core.Editing;

/// <summary>Win2D effect values for an <see cref="EditRecipe"/>.</summary>
public sealed record EffectParameters(
    float Exposure,
    float Contrast,
    float Saturation,
    float Temperature,
    float BrightnessOffset,
    int RotationDegrees)
{
    public static EffectParameters From(EditRecipe r) => new(
        Exposure: (float)(2 * r.Exposure),          // ExposureEffect: -2..2
        Contrast: (float)r.Contrast,                 // ContrastEffect: -1..1
        Saturation: (float)(1 + r.Saturation),       // SaturationEffect: 0..2 (1 = unchanged)
        Temperature: (float)r.Warmth,                // TemperatureAndTintEffect: -1..1
        BrightnessOffset: (float)(0.25 * r.Brightness), // added to R, G and B in a ColorMatrixEffect
        RotationDegrees: 90 * r.QuarterTurns);
}
