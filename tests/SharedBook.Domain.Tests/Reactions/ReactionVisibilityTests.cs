using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Reactions;

/// <summary>
/// Les tests de la règle centrale : je vois une réaction si son auteur m'y a donné accès
/// ET si j'ai terminé le chapitre où elle est placée.
/// </summary>
public sealed class ReactionVisibilityTests
{
    private const int ReactionChapter = 5;

    private readonly UserId _author = UserId.New();
    private readonly UserId _viewer = UserId.New();
    private readonly BookId _book = BookId.New();

    // xUnit crée une nouvelle instance de la classe pour chaque test :
    // les champs ci-dessus sont donc neufs à chaque fois, les tests ne se marchent pas dessus.

    [Fact]
    public void Author_AlwaysSeesOwnReaction()
    {
        var reaction = CreateReaction(ReactionVisibility.Private);

        Assert.True(reaction.IsVisibleTo(_author, viewerReading: null, viewerIsFriendOfAuthor: false));
    }

    [Theory]
    [InlineData(3, false)] // deux chapitres de retard
    [InlineData(4, false)] // en train de lire le chapitre de la réaction : pas encore terminé
    [InlineData(5, true)]  // vient de terminer le chapitre de la réaction
    [InlineData(20, true)] // bien plus loin
    public void Friend_SeesReactionOnlyOnceChapterIsFinished(int viewerLastFinishedChapter, bool expected)
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = ReadingAt(viewerLastFinishedChapter, _viewer, _book);

        Assert.Equal(expected, reaction.IsVisibleTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void Friend_WhoFinishedTheBook_SeesReaction()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = FinishedReading(_viewer, _book);

        Assert.True(reaction.IsVisibleTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void Friend_WhoHasNotStartedTheBook_DoesNotSeeReaction()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);

        Assert.False(reaction.IsVisibleTo(_viewer, viewerReading: null, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void NonFriend_DoesNotSeeReaction_EvenAfterTheChapter()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var viewerReading = FinishedReading(_viewer, _book);

        Assert.False(reaction.IsVisibleTo(_viewer, viewerReading, viewerIsFriendOfAuthor: false));
    }

    [Fact]
    public void PrivateReaction_IsHiddenFromFriends()
    {
        var reaction = CreateReaction(ReactionVisibility.Private);
        var viewerReading = FinishedReading(_viewer, _book);

        Assert.False(reaction.IsVisibleTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void PrivateReaction_SharedLater_BecomesVisibleToFriends()
    {
        var reaction = CreateReaction(ReactionVisibility.Private);
        var viewerReading = FinishedReading(_viewer, _book);

        reaction.ChangeVisibility(_author, ReactionVisibility.Friends);

        Assert.True(reaction.IsVisibleTo(_viewer, viewerReading, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void ReadingOfAnotherBook_IsRejected()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var readingOfAnotherBook = FinishedReading(_viewer, BookId.New());

        Assert.Throws<ArgumentException>(
            () => reaction.IsVisibleTo(_viewer, readingOfAnotherBook, viewerIsFriendOfAuthor: true));
    }

    [Fact]
    public void ReadingOfAnotherUser_IsRejected()
    {
        var reaction = CreateReaction(ReactionVisibility.Friends);
        var readingOfSomeoneElse = FinishedReading(UserId.New(), _book);

        Assert.Throws<ArgumentException>(
            () => reaction.IsVisibleTo(_viewer, readingOfSomeoneElse, viewerIsFriendOfAuthor: true));
    }

    // L'auteur est au chapitre 5 (il a terminé le 4) et y réagit.
    private Reaction CreateReaction(ReactionVisibility visibility) =>
        Reaction.Create(
            ReadingAt(ReactionChapter - 1, _author, _book),
            ReactionChapter,
            new EmotionContent(Emotion.Shock),
            visibility,
            Now);
}
