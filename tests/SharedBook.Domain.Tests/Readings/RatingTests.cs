using SharedBook.Domain.Common;
using SharedBook.Domain.Readings;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Readings;

/// <summary>Les notes : de 1 à 5 étoiles, une fois le livre terminé, et une moyenne qui ne trahit personne.</summary>
public sealed class RatingTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public void Rating_OutsideOneToFive_Throws(int stars) =>
        Assert.Throws<DomainException>(() => Rating.Of(stars));

    [Fact]
    public void Rate_UnfinishedBook_Throws()
    {
        var reading = ReadingAt(lastFinishedChapter: 3);

        Assert.Throws<DomainException>(() => reading.Rate(Rating.Of(4)));
        Assert.Null(reading.Rating);
    }

    [Fact]
    public void Rate_FinishedBook_KeepsTheRating_AndCanChangeIt()
    {
        var reading = FinishedReading();

        reading.Rate(Rating.Of(3));
        reading.Rate(Rating.Of(5));

        Assert.Equal(Rating.Of(5), reading.Rating);
    }

    [Fact]
    public void AlreadyRead_IsFinishedRightAway_AndCanBeRated()
    {
        var reading = Reading.AlreadyRead(Domain.Users.UserId.New(), Domain.Books.BookId.New(), Now);

        reading.Rate(Rating.Of(4));

        Assert.True(reading.IsFinished);
        Assert.Equal(Now, reading.FinishedAt);
        Assert.True(reading.HasFinishedChapter(42)); // toutes les réactions de ses amis lui sont ouvertes
    }

    [Theory]
    [InlineData(new[] { 5 }, 1, null)]
    [InlineData(new[] { 5, 4 }, 2, null)]
    [InlineData(new[] { 5, 4, 4 }, 3, 4.3)]
    [InlineData(new[] { 5, 4, 4, 2 }, 4, 3.8)]
    [InlineData(new[] { 4, 4, 4, 5 }, 4, 4.3)] // 4,25 : arrondi au plus proche, vers le haut
    public void Summary_ShowsTheAverage_FromThreeRatings_WithOneDecimal(int[] stars, int expectedCount, double? expectedAverage)
    {
        var summary = RatingSummary.From([.. stars.Select(Rating.Of)]);

        Assert.Equal(expectedCount, summary.Count);
        Assert.Equal(expectedAverage, summary.Average);
    }
}
