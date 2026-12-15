using GrannyView.Core.Editing;

namespace GrannyView.Core.Tests.Editing;

public class EditRecipeTests
{
    [Fact]
    public void Default_IsIdentity() => Assert.True(new EditRecipe().IsIdentity);

    [Fact]
    public void AnySlider_NotIdentity() => Assert.False(new EditRecipe(Warmth: 0.1).IsIdentity);

    [Fact]
    public void From_MapsToWin2DRanges()
    {
        var p = EffectParameters.From(new EditRecipe(Exposure: 0.5, Saturation: -1, Brightness: 1, QuarterTurns: 3));
        Assert.Equal(1.0f, p.Exposure);
        Assert.Equal(0f, p.Saturation);
        Assert.Equal(0.25f, p.BrightnessOffset);
        Assert.Equal(270, p.RotationDegrees);
    }

    [Fact]
    public void RotateRight_WrapsAround() => Assert.Equal(0, new EditRecipe(QuarterTurns: 3).RotateRight().QuarterTurns);

    [Fact]
    public void RotateLeft_WrapsAround() => Assert.Equal(3, new EditRecipe().RotateLeft().QuarterTurns);
}
