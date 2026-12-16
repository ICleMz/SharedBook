using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Reactions;

public sealed class ReactionTests
{
    private static readonly ReactionContent AnyContent = new EmotionContent(Emotion.Love);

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
}
