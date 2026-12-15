using GrannyView.Core.History;

namespace GrannyView.Core.Tests.History;

public class PhotoKeyTests
{
    [Fact]
    public void ToStorageString_LowercasesNameAndFormatsTimestamp() =>
        Assert.Equal("img_1.jpg|10|20260701093005",
            new PhotoKey("IMG_1.JPG", 10, new DateTime(2026, 7, 1, 9, 30, 5)).ToStorageString());
}
