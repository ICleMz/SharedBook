using SharedBook.Application.Common;
using SharedBook.Application.Reactions;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Reactions;

public sealed class PostReactionHandlerTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryReactionRepository _reactions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly PostReactionHandler _handler;

    private readonly User _author;
    private readonly BookId _bookId = BookId.New();

    public PostReactionHandlerTests()
    {
        _handler = new PostReactionHandler(_users, _readings, _reactions, _unitOfWork, new FixedTimeProvider(Now));

        // L'auteur a terminé le chapitre 2 : il lit le chapitre 3.
        _author = _users.Add(User.Create("Léa"));
        _readings.Add(ReadingAt(_author.Id, _bookId, lastFinishedChapter: 2));
    }

    [Fact]
    public async Task Handle_PostsTheReaction()
    {
        var content = new TextContent("Je ne m'attendais pas du tout à ça !");

        var reactionId = await _handler.HandleAsync(
            new PostReactionCommand(_author.Id, _bookId, Chapter: 3, content, ReactionVisibility.Friends),
            Cancellation);

        var reaction = Assert.Single(_reactions.Items);
        Assert.Equal(reactionId, reaction.Id);
        Assert.Equal(_author.Id, reaction.AuthorId);
        Assert.Equal(_bookId, reaction.BookId);
        Assert.Equal(3, reaction.Chapter);
        Assert.Equal(content, reaction.Content);
        Assert.Equal(ReactionVisibility.Friends, reaction.Visibility);
        Assert.Equal(Now, reaction.CreatedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WithoutVisibility_UsesTheAuthorsDefault()
    {
        _author.ChangeDefaultVisibility(ReactionVisibility.Private);

        await _handler.HandleAsync(
            new PostReactionCommand(_author.Id, _bookId, Chapter: 3, new EmotionContent(Emotion.Love)),
            Cancellation);

        Assert.Equal(ReactionVisibility.Private, Assert.Single(_reactions.Items).Visibility);
    }

    [Fact]
    public async Task Handle_WithVisibility_OverridesTheAuthorsDefault()
    {
        _author.ChangeDefaultVisibility(ReactionVisibility.Private);

        await _handler.HandleAsync(
            new PostReactionCommand(_author.Id, _bookId, Chapter: 3, new EmotionContent(Emotion.Love), ReactionVisibility.Friends),
            Cancellation);

        Assert.Equal(ReactionVisibility.Friends, Assert.Single(_reactions.Items).Visibility);
    }

    [Fact]
    public async Task Handle_BookNotStarted_ThrowsNotFound()
    {
        var command = new PostReactionCommand(_author.Id, BookId.New(), Chapter: 1, new EmotionContent(Emotion.Love));

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Empty(_reactions.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ChapterNotReachedYet_ThrowsAndSavesNothing()
    {
        // L'auteur lit le chapitre 3 : réagir au chapitre 10 pourrait spoiler ses amis.
        var command = new PostReactionCommand(_author.Id, _bookId, Chapter: 10, new EmotionContent(Emotion.Shock));

        await Assert.ThrowsAsync<DomainException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Empty(_reactions.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
