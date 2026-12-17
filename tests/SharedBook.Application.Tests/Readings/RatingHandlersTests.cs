using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Common;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

/// <summary>
/// Noter un livre, et voir ses notes : la moyenne pour tous (anonyme), les notes une à une pour les amis seulement.
/// </summary>
public sealed class RatingHandlersTests
{
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly BookId _bookId = BookId.New();

    // Léa regarde les notes. Manon est son amie, Chloé ne l'est pas.
    private readonly User _lea;
    private readonly User _manon;
    private readonly User _chloe;

    public RatingHandlersTests()
    {
        _lea = _users.Add(User.Create("Léa"));
        _manon = _users.Add(User.Create("Manon"));
        _chloe = _users.Add(User.Create("Chloé"));
        _friendships.AddFriends(_lea.Id, _manon.Id);
    }

    [Fact]
    public async Task RateBook_FinishedBook_SavesTheRating()
    {
        var reading = Reading.AlreadyRead(_lea.Id, _bookId, Now);
        _readings.Add(reading);

        await new RateBookHandler(_readings, _unitOfWork).HandleAsync(new RateBookCommand(_lea.Id, _bookId, 4), Cancellation);

        Assert.Equal(Rating.Of(4), reading.Rating);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task RateBook_BookInProgress_IsRefused()
    {
        _readings.Add(ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 3));

        await Assert.ThrowsAsync<DomainException>(
            () => new RateBookHandler(_readings, _unitOfWork).HandleAsync(new RateBookCommand(_lea.Id, _bookId, 4), Cancellation));

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task BookRatings_ShowFriendsRatings_ButNotOtherReaders()
    {
        Rated(_lea, 4);
        Rated(_manon, 5);
        Rated(_chloe, 2);

        var ratings = await GetRatingsAsync();

        Assert.Equal(Rating.Of(4), ratings.Mine);
        var friend = Assert.Single(ratings.Friends); // Chloé n'est pas son amie : sa note n'est pas montrée
        Assert.Equal(new FriendRating("Manon", Rating.Of(5)), friend);
        Assert.Equal(new RatingSummary(3, 3.7), ratings.Summary); // mais elle compte dans la moyenne, anonyme
    }

    [Fact]
    public async Task BookRatings_TooFewRatings_NoAverage()
    {
        Rated(_manon, 5);
        Rated(_chloe, 1);

        var ratings = await GetRatingsAsync();

        Assert.Equal(2, ratings.Summary.Count);
        Assert.Null(ratings.Summary.Average);
        Assert.Null(ratings.Mine);
    }

    [Fact]
    public async Task BookRatings_FriendWhoHasNotRated_IsNotListed()
    {
        _readings.Add(ReadingAt(_manon.Id, _bookId, lastFinishedChapter: 5));

        Assert.Empty((await GetRatingsAsync()).Friends);
    }

    private void Rated(User reader, int stars)
    {
        var reading = Reading.AlreadyRead(reader.Id, _bookId, Now);
        reading.Rate(Rating.Of(stars));
        _readings.Add(reading);
    }

    private Task<BookRatings> GetRatingsAsync() =>
        new GetBookRatingsHandler(_readings, _friendships, _users).HandleAsync(new GetBookRatingsQuery(_lea.Id, _bookId), Cancellation);
}
