using SharedBook.Application.Common;
using SharedBook.Application.Reactions;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Reactions;

/// <summary>
/// Ce qui attend Léa plus loin dans le livre. Ce que chaque mode laisse voir est testé dans le Domain ;
/// ici, on vérifie le tri des réactions candidates et ce qui part vers l'app.
/// </summary>
public sealed class GetUpcomingReactionsHandlerTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryReactionRepository _reactions = new();
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly InMemoryVoiceListenRepository _listens = new();
    private readonly GetUpcomingReactionsHandler _handler;

    // Léa en est au chapitre 3 (elle a terminé le 2). Manon est son amie, Chloé ne l'est pas.
    private readonly User _lea;
    private readonly User _manon;
    private readonly User _chloe;
    private readonly BookId _bookId = BookId.New();

    public GetUpcomingReactionsHandlerTests()
    {
        _handler = new GetUpcomingReactionsHandler(_readings, _friendships, _reactions, _users, _listens);

        _lea = _users.Add(User.Create("Léa"));
        _manon = _users.Add(User.Create("Manon"));
        _chloe = _users.Add(User.Create("Chloé"));
        _friendships.AddFriends(_lea.Id, _manon.Id);
    }

    [Fact]
    public async Task Landmarks_ShowWhereFriendsReacted_WithoutTheContent()
    {
        LeaIsAtChapterThree(ReadingMode.Landmarks);
        var voice = Post(_manon, chapter: 5, new VoiceContent(TimeSpan.FromSeconds(40)));

        var upcoming = Assert.Single(await GetUpcomingAsync());

        Assert.Equal(voice.Id, upcoming.Id);
        Assert.Equal(5, upcoming.Chapter);
        Assert.Equal("Manon", upcoming.AuthorName);
        Assert.True(upcoming.IsVoice);
        Assert.Null(upcoming.Content);
        Assert.Null(upcoming.CreatedAt);
    }

    [Fact]
    public async Task Everything_ShowsTheContentToo()
    {
        LeaIsAtChapterThree(ReadingMode.Everything);
        var text = Post(_manon, chapter: 5, new TextContent("Je n'en reviens pas."));

        var upcoming = Assert.Single(await GetUpcomingAsync());

        Assert.Equal(text.Content, upcoming.Content);
        Assert.Equal(text.CreatedAt, upcoming.CreatedAt);
        Assert.False(upcoming.IsVoice);
    }

    [Fact]
    public async Task Surprise_ShowsNothing()
    {
        LeaIsAtChapterThree(ReadingMode.Surprise);
        Post(_manon, chapter: 5);

        Assert.Empty(await GetUpcomingAsync());
    }

    [Fact]
    public async Task OnlyFriendsReactionsAhead_InTheOrderOfTheBook()
    {
        LeaIsAtChapterThree(ReadingMode.Landmarks);
        Post(_manon, chapter: 2);                                          // déjà débloquée : derrière Léa
        var atNine = Post(_manon, chapter: 9, postedAt: Now);
        var atFour = Post(_manon, chapter: 4, postedAt: Now.AddHours(1));
        var atThree = Post(_manon, chapter: 3, postedAt: Now.AddHours(2)); // le chapitre en cours
        Post(_manon, chapter: 6, visibility: ReactionVisibility.Private);  // privée
        Post(_chloe, chapter: 5);                                          // pas une amie
        Post(_lea, chapter: 3);                                            // la sienne

        var upcoming = await GetUpcomingAsync();

        ReactionId[] expected = [atThree.Id, atFour.Id, atNine.Id];
        Assert.Equal(expected, upcoming.Select(reaction => reaction.Id));
    }

    [Fact]
    public async Task FinishedBook_HasNothingAhead()
    {
        var reading = ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 2, ReadingMode.Everything);
        reading.FinishBook(Now);
        _readings.Add(reading);
        Post(_manon, chapter: 5);

        Assert.Empty(await GetUpcomingAsync());
    }

    [Fact]
    public async Task BookNotStarted_ThrowsNotFound()
    {
        Post(_manon, chapter: 5);

        await Assert.ThrowsAsync<NotFoundException>(GetUpcomingAsync);
    }

    private void LeaIsAtChapterThree(ReadingMode mode) =>
        _readings.Add(ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 2, mode));

    /// <summary>Publie une réaction de cet auteur, qui est en train de lire ce chapitre.</summary>
    private Reaction Post(
        User author,
        int chapter,
        ReactionContent? content = null,
        ReactionVisibility visibility = ReactionVisibility.Friends,
        DateTimeOffset? postedAt = null)
    {
        var authorReading = ReadingAt(author.Id, _bookId, lastFinishedChapter: chapter - 1);
        var reaction = Reaction.Create(
            authorReading,
            chapter,
            content ?? new EmotionContent(Emotion.Shock),
            visibility,
            postedAt ?? Now);
        _reactions.Add(reaction);
        return reaction;
    }

    private Task<IReadOnlyList<UpcomingReaction>> GetUpcomingAsync() =>
        _handler.HandleAsync(new GetUpcomingReactionsQuery(_lea.Id, _bookId), Cancellation);
}
