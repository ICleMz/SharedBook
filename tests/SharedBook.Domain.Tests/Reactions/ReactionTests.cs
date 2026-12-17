using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Reactions;

public sealed class ReactionTests
{
    private static readonly ReactionContent AnyContent = new EmotionContent(Emotion.Love);
    private static readonly ReactionContent Voice = new VoiceContent(TimeSpan.FromSeconds(30));

    [Fact]
    public void Create_TakesAuthorAndBookFromTheReading()
    {
        var reading = ReadingAt(lastFinishedChapter: 2);

        var reaction = Reaction.Create(reading, chapter: 3, AnyContent, ReactionVisibility.Friends, Now);

        Assert.Equal(reading.UserId, reaction.AuthorId);
        Assert.Equal(reading.BookId, reaction.BookId);
        Assert.Equal(3, reaction.Chapter);
        Assert.Equal(AnyContent, reaction.Content);
        Assert.Equal(ReactionVisibility.Friends, reaction.Visibility);
        Assert.Equal(Now, reaction.CreatedAt);
    }

    [Theory]
    [InlineData(1)] // trop loin en arrière
    [InlineData(4)] // pas encore commencé
    public void Create_AtAChapterNotAllowedByTheReading_Throws(int chapter)
    {
        var reading = ReadingAt(lastFinishedChapter: 2);

        Assert.Throws<DomainException>(
            () => Reaction.Create(reading, chapter, AnyContent, ReactionVisibility.Friends, Now));
    }

    [Fact]
    public void ChangeVisibility_ByAnotherUser_Throws()
    {
        var reaction = Reaction.Create(
            ReadingAt(lastFinishedChapter: 0), chapter: 1, AnyContent, ReactionVisibility.Friends, Now);

        Assert.Throws<DomainException>(() => reaction.ChangeVisibility(UserId.New(), ReactionVisibility.Private));
    }

    [Fact]
    public void ChangeVisibility_ByAuthor_UpdatesVisibility()
    {
        var reaction = Reaction.Create(
            ReadingAt(lastFinishedChapter: 0), chapter: 1, AnyContent, ReactionVisibility.Friends, Now);

        reaction.ChangeVisibility(reaction.AuthorId, ReactionVisibility.Private);

        Assert.Equal(ReactionVisibility.Private, reaction.Visibility);
    }

    [Fact]
    public void Create_WithAnIdChosenByTheApp_KeepsIt()
    {
        var id = ReactionId.New();

        var reaction = Reaction.Create(ReadingAt(lastFinishedChapter: 0), chapter: 1, Voice, ReactionVisibility.Friends, Now, id);

        Assert.Equal(id, reaction.Id);
    }

    [Fact]
    public void Create_WithAnEmptyId_Throws() =>
        Assert.Throws<DomainException>(() => Reaction.Create(
            ReadingAt(lastFinishedChapter: 0), chapter: 1, Voice, ReactionVisibility.Friends, Now, new ReactionId(Guid.Empty)));

    [Fact]
    public void ListenedBy_AFriend_RemembersWhoAndWhen()
    {
        var voice = Reaction.Create(ReadingAt(lastFinishedChapter: 0), chapter: 1, Voice, ReactionVisibility.Friends, Now);
        var listenerId = UserId.New();

        var listen = voice.ListenedBy(listenerId, Now);

        Assert.Equal(voice.Id, listen.ReactionId);
        Assert.Equal(listenerId, listen.ListenerId);
        Assert.Equal(Now, listen.ListenedAt);
    }

    [Fact]
    public void ListenedBy_ATextReaction_Throws()
    {
        var text = Reaction.Create(ReadingAt(lastFinishedChapter: 0), chapter: 1, AnyContent, ReactionVisibility.Friends, Now);

        Assert.Throws<DomainException>(() => text.ListenedBy(UserId.New(), Now));
    }

    [Fact]
    public void ListenedBy_TheAuthor_Throws()
    {
        var voice = Reaction.Create(ReadingAt(lastFinishedChapter: 0), chapter: 1, Voice, ReactionVisibility.Friends, Now);

        Assert.Throws<DomainException>(() => voice.ListenedBy(voice.AuthorId, Now));
    }

    [Fact]
    public void IsUnheardBy_OnlyAFriendsVoiceNotListenedYet()
    {
        var voice = Reaction.Create(ReadingAt(lastFinishedChapter: 0), chapter: 1, Voice, ReactionVisibility.Friends, Now);
        var text = Reaction.Create(ReadingAt(lastFinishedChapter: 0), chapter: 1, AnyContent, ReactionVisibility.Friends, Now);
        var friendId = UserId.New();

        Assert.True(voice.IsUnheardBy(friendId, hasListened: false));
        Assert.False(voice.IsUnheardBy(friendId, hasListened: true));
        Assert.False(voice.IsUnheardBy(voice.AuthorId, hasListened: false));
        Assert.False(text.IsUnheardBy(friendId, hasListened: false));
    }
}
