using GrannyView.Core.Editing;

namespace GrannyView.Core.Tests.Editing;

public class EditOutputsTests
{
    [Fact]
    public void Jpeg_AllowsReplaceAndCopy() =>
        Assert.Equal([EditSaveMode.Replace, EditSaveMode.Copy], EditOutputs.AllowedModes("a.jpg"));

    [Fact]
    public void Raw_OnlyCopy() => Assert.Equal([EditSaveMode.Copy], EditOutputs.AllowedModes("a.CR2"));

    [Fact]
    public void EditedFileName_AlwaysJpeg() => Assert.Equal("IMG_1_edited.jpg", EditOutputs.EditedFileName("IMG_1.HEIC"));
}
