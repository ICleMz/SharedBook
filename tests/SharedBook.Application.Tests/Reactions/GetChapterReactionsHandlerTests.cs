using SharedBook.Application.Reactions;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Reactions;

/// <summary>
/// La règle de visibilité est déjà testée en détail dans le Domain. Ici, on vérifie que le cas d'usage
/// lui donne les bonnes informations (la lecture de Léa, ses amis) et présente bien le résultat.
/// </summary>
public sealed class GetChapterReactionsHandlerTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryReactionRepository _reactions = new();
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly InMemoryVoiceListenRepository _listens = new();
    private readonly GetChapterReactionsHandler _handler;

    // Léa consulte les réactions. Manon est son amie, Chloé ne l'est pas.
    private readonly User _lea;
    private readonly User _manon;
    private readonly User _chloe;
    private readonly BookId _bookId = BookId.New();

    public GetChapterReactionsHandlerTests()
    {
        _handler = new GetChapterReactionsHandler(_readings, _friendships, _reactions, _users, _listens);

        _lea = _users.Add(User.Create("Léa"));
        _manon = _users.Add(User.Create("Manon"));
        _chloe = _users.Add(User.Create("Chloé"));
        _friendships.AddFriends(_lea.Id, _manon.Id);
    }

    [Fact]
    public async Task Handle_ChapterFinished_ShowsFriendsReactions()
    {
        LeaHasFinished(chapter: 3);
        var reaction = Post(_manon, chapter: 3);

        var result = await GetReactionsAsync(chapter: 3);

        var shown = Assert.Single(result);
        Assert.Equal(reaction.Id, shown.Id);
        Assert.Equal(_manon.Id, shown.AuthorId);
        Assert.Equal("Manon", shown.AuthorName);
        Assert.Equal(reaction.Content, shown.Content);
    }

    [Fact]
    public async Task Handle_FlagsTheFriendsVoicesNotHeardYet()
    {
        LeaHasFinished(chapter: 3);
        var voice = new VoiceContent(TimeSpan.FromSeconds(30));
        var heard = Post(_manon, chapter: 3, content: voice);
        var notHeard = Post(_manon, chapter: 3, content: voice);
        var own = Post(_lea, chapter: 3, content: voice);
        var emotion = Post(_manon, chapter: 3);
        _listens.Add(heard.ListenedBy(_lea.Id, Now));

        var unheard = (await GetReactionsAsync(chapter: 3)).ToDictionary(reaction => reaction.Id, reaction => reaction.IsUnheard);

        Assert.False(unheard[heard.Id]);
        Assert.True(unheard[notHeard.Id]);
        Assert.False(unheard[own.Id]); // son propre vocal n'a pas de pastille
        Assert.False(unheard[emotion.Id]); // une émotion ne s'écoute pas
    }

    [Fact]
    public async Task Handle_ChapterNotFinished_HidesFriendsReactions()
    {
        LeaHasFinished(chapter: 2);
        Post(_manon, chapter: 3);

        Assert.Empty(await GetReactionsAsync(chapter: 3));
    }

    [Fact]
    public async Task Handle_ChapterNotFinished_StillShowsOwnReactions()
    {
        LeaHasFinished(chapter: 2);
        var ownReaction = Post(_lea, chapter: 3);

        var shown = Assert.Single(await GetReactionsAsync(chapter: 3));

        Assert.Equal(ownReaction.Id, shown.Id);
    }

    [Fact]
    public async Task Handle_HidesPrivateReactionsAndNonFriends()
    {
        LeaHasFinished(chapter: 3);
        Post(_manon, chapter: 3, ReactionVisibility.Private);
        Post(_chloe, chapter: 3);

        Assert.Empty(await GetReactionsAsync(chapter: 3));
    }

    [Fact]
    public async Task Handle_BookNotStarted_ShowsNothing()
    {
        Post(_manon, chapter: 1);

        Assert.Empty(await GetReactionsAsync(chapter: 1));
    }

    [Fact]
    public async Task Handle_ReturnsReactionsInChronologicalOrder()
    {
        LeaHasFinished(chapter: 3);
        var latest = Post(_manon, chapter: 3, postedAt: Now.AddHours(2));
        var earliest = Post(_lea, chapter: 3, postedAt: Now);
        var middle = Post(_manon, chapter: 3, postedAt: Now.AddHours(1));

        var result = await GetReactionsAsync(chapter: 3);

        ReactionId[] expected = [earliest.Id, middle.Id, latest.Id];
        Assert.Equal(expected, result.Select(reaction => reaction.Id));
    }

    [Fact]
    public async Task Handle_Range_ShowsEveryUnlockedChapter_ChapterByChapter()
    {
        // Léa a lu du chapitre 1 au 5 d'une traite. Manon a réagi aux chapitres 2, 5 et 6.
        LeaHasFinished(chapter: 5);
        var atFive = Post(_manon, chapter: 5, postedAt: Now);
        var atTwo = Post(_manon, chapter: 2, postedAt: Now.AddHours(1));
        Post(_manon, chapter: 6);

        var result = await _handler.HandleAsync(new GetChapterReactionsQuery(_lea.Id, _bookId, 1, 6), Cancellation);

        // Le chapitre 6 n'est pas terminé : il reste caché. Les autres viennent dans l'ordre du livre.
        ReactionId[] expected = [atTwo.Id, atFive.Id];
        Assert.Equal(expected, result.Select(reaction => reaction.Id));
        Assert.Equal([2, 5], result.Select(reaction => reaction.Chapter));
    }

    [Fact]
    public async Task Handle_EmptyRange_ShowsNothing()
    {
        LeaHasFinished(chapter: 5);
        Post(_manon, chapter: 3);

        Assert.Empty(await _handler.HandleAsync(new GetChapterReactionsQuery(_lea.Id, _bookId, 4, 2), Cancellation));
    }

    private void LeaHasFinished(int chapter) => _readings.Add(ReadingAt(_lea.Id, _bookId, chapter));

    /// <summary>Publie une réaction de cet auteur, qui est en train de lire ce chapitre.</summary>
    private Reaction Post(
        User author,
        int chapter,
        ReactionVisibility visibility = ReactionVisibility.Friends,
        DateTimeOffset? postedAt = null,
        ReactionContent? content = null)
    {
        // La lecture de l'auteur ne sert qu'à créer la réaction : seule celle de Léa compte pour la visibilité.
        var authorReading = ReadingAt(author.Id, _bookId, lastFinishedChapter: chapter - 1);
        var reaction = Reaction.Create(
            authorReading, chapter, content ?? new EmotionContent(Emotion.Love), visibility, postedAt ?? Now);
        _reactions.Add(reaction);
        return reaction;
    }

    private Task<IReadOnlyList<ChapterReaction>> GetReactionsAsync(int chapter) =>
        _handler.HandleAsync(new GetChapterReactionsQuery(_lea.Id, _bookId, chapter), Cancellation);
}
