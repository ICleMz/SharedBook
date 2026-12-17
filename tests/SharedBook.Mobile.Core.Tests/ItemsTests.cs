using SharedBook.Mobile.Core.ViewModels;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

public sealed class ItemsTests
{
    [Theory]
    [InlineData(0, "aujourd'hui")]
    [InlineData(1, "hier")]
    [InlineData(4, "il y a 4 jours")]
    [InlineData(9, "il y a une semaine")]
    [InlineData(16, "il y a 2 semaines")]
    [InlineData(280, "en mars")] // cette année
    [InlineData(400, "en novembre 2025")] // l'an dernier
    public void DescribeWhen_SaysWhenTheFriendReacted(int daysAgo, string expected) =>
        Assert.Equal(expected, ReactionCard.DescribeWhen(Now.AddDays(-daysAgo), Now));

    [Fact]
    public void DescribeFriendsReading_NamesThemNaturally()
    {
        Assert.Null(ReadingCard.DescribeFriendsReading([]));
        Assert.Equal("Manon le lit aussi", ReadingCard.DescribeFriendsReading(["Manon"]));
        Assert.Equal("Chloé et Manon le lisent aussi", ReadingCard.DescribeFriendsReading(["Chloé", "Manon"]));
        Assert.Equal("Chloé, Hugo et Manon le lisent aussi", ReadingCard.DescribeFriendsReading(["Chloé", "Hugo", "Manon"]));
    }

    [Fact]
    public void Covers_GiveEachBookAlwaysTheSameColor() =>
        Assert.Equal(Covers.ColorFor("Les Misérables"), Covers.ColorFor("Les Misérables"));
}
