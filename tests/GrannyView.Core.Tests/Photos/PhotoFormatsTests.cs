using GrannyView.Core.Photos;

namespace GrannyView.Core.Tests.Photos;

public class PhotoFormatsTests
{
    [Theory]
    [InlineData("IMG_1.CR3", true)]
    [InlineData("IMG_1.jpg", true)]
    [InlineData("IMG_1.HEIC", true)]
    [InlineData("MOV_1.MP4", false)]
    [InlineData("notes.txt", false)]
    public void IsPhoto_RecognisesPhotoExtensions(string name, bool expected) =>
        Assert.Equal(expected, PhotoFormats.IsPhoto(name));

    [Theory]
    [InlineData("a.JPEG", true)]
    [InlineData("a.jpg", true)]
    [InlineData("a.heic", false)]
    [InlineData("a.CR2", false)]
    public void IsJpeg_OnlyJpegExtensions(string name, bool expected) =>
        Assert.Equal(expected, PhotoFormats.IsJpeg(name));
}
