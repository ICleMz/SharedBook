using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

public sealed class GetMyReadingsHandlerTests
{
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly GetMyReadingsHandler _handler;

    public GetMyReadingsHandlerTests() => _handler = new GetMyReadingsHandler(_readings, _books, _friendships, _users);

    [Fact]
    public async Task Handle_ListsReadingsInProgressFirst_WithFriendsReadingTheSameBook()
    {
        var lea = _users.Add(User.Create("Léa"));
        var manon = _users.Add(User.Create("Manon"));
        var chloe = _users.Add(User.Create("Chloé"));
        var stranger = _users.Add(User.Create("Inconnu"));
        _friendships.AddFriends(lea.Id, manon.Id);
        _friendships.AddFriends(chloe.Id, lea.Id);
        var miserables = _books.Add(Book.Create("Les Misérables", ["Victor Hugo"]));
        var camus = _books.Add(Book.Create("L'Étranger", ["Albert Camus"]));

        var finished = Reading.Start(lea.Id, camus.Id, Now);
        finished.FinishBook(Now);
        _readings.Add(finished);
        _readings.Add(ReadingAt(lea.Id, miserables.Id, lastFinishedChapter: 7));
        _readings.Add(ReadingAt(manon.Id, miserables.Id, lastFinishedChapter: 14));
        _readings.Add(ReadingAt(chloe.Id, miserables.Id, lastFinishedChapter: 2));
        _readings.Add(ReadingAt(stranger.Id, miserables.Id, lastFinishedChapter: 3)); // pas un ami : on ne le montre pas

        var readings = await _handler.HandleAsync(new GetMyReadingsQuery(lea.Id), Cancellation);

        Assert.Equal(2, readings.Count);
        var current = readings[0];
        Assert.Equal("Les Misérables", current.Book.Title);
        Assert.Equal(8, current.CurrentChapter);
        string[] expectedFriends = ["Chloé", "Manon"];
        Assert.Equal(expectedFriends, current.FriendsReading);
        Assert.Equal("L'Étranger", readings[1].Book.Title);
        Assert.NotNull(readings[1].FinishedAt);
    }

    [Fact]
    public async Task Handle_NoReading_ReturnsAnEmptyList() =>
        Assert.Empty(await _handler.HandleAsync(new GetMyReadingsQuery(UserId.New()), Cancellation));
}
