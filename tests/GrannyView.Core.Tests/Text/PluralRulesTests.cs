using GrannyView.Core.Text;

namespace GrannyView.Core.Tests.Text;

public class PluralRulesTests
{
    [Theory]
    [InlineData(1, PluralForm.One)]
    [InlineData(0, PluralForm.Other)]
    [InlineData(42, PluralForm.Other)]
    public void For_PicksForm(int count, PluralForm expected) => Assert.Equal(expected, PluralRules.For(count));

    [Fact]
    public void SyncButtonKey_One() => Assert.Equal("SyncButton_One", PluralRules.SyncButtonKey(1));

    [Fact]
    public void SyncButtonKey_Other() => Assert.Equal("SyncButton_Other", PluralRules.SyncButtonKey(7));
}
