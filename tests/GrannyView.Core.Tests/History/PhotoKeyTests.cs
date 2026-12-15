using GrannyView.Core.History;

namespace GrannyView.Core.Tests.History;

public class PhotoKeyTests
{
    [Fact]
    public void ToStorageString_IsLowercaseNameAndSize() =>
        Assert.Equal("img_1.jpg|10",
            new PhotoKey("IMG_1.JPG", 10, new DateTime(2026, 7, 1, 9, 30, 5)).ToStorageString());

    [Fact]
    public void SameFileFromDifferentSources_SameKey_EvenIfDatesDiffer() =>
        // The import service reports its own date; the folder scan reads EXIF (and DST shifts file times).
        Assert.Equal(
            new PhotoKey("IMG_1.JPG", 10, new DateTime(2026, 7, 1, 9, 30, 5)).ToStorageString(),
            new PhotoKey("IMG_1.JPG", 10, new DateTime(2026, 7, 1, 10, 30, 5)).ToStorageString());
}
