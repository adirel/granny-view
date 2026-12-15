namespace GrannyView.Core.Editing;

/// <summary>
/// The basic adjustments for one photo (design §6.5). Sliders are in [-1, 1], 0 = unchanged;
/// <see cref="QuarterTurns"/> is clockwise 90° turns (0..3).
/// </summary>
public sealed record EditRecipe(
    double Brightness = 0,
    double Contrast = 0,
    double Saturation = 0,
    double Warmth = 0,
    double Exposure = 0,
    int QuarterTurns = 0)
{
    public bool IsIdentity => this == new EditRecipe();

    public EditRecipe RotateRight() => this with { QuarterTurns = (QuarterTurns + 1) % 4 };

    public EditRecipe RotateLeft() => this with { QuarterTurns = (QuarterTurns + 3) % 4 };
}
