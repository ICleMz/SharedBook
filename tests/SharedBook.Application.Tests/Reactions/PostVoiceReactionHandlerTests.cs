using SharedBook.Application.Common;
using SharedBook.Application.Reactions;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Reactions;

public sealed class PostVoiceReactionHandlerTests
{
    private static readonly byte[] Recording = [1, 2, 3, 4, 5, 6, 7, 8];

    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryReactionRepository _reactions = new();
    private readonly InMemoryVoiceStore _voices = new();
    private readonly FakeVoiceRecordingReader _recordingReader = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private readonly User _author;
    private readonly BookId _bookId = BookId.New();

    public PostVoiceReactionHandlerTests()
    {
        // L'auteur a terminé le chapitre 2 : il lit le chapitre 3.
        _author = _users.Add(User.Create("Léa"));
        _readings.Add(ReadingAt(_author.Id, _bookId, lastFinishedChapter: 2));
    }

    [Fact]
    public async Task Handle_PublishesTheVoice_WithTheDurationReadFromTheFile()
    {
        var reactionId = ReactionId.New();

        var posted = await Handler().HandleAsync(Command(reactionId, ReactionVisibility.Friends), Cancellation);

        Assert.Equal(new PostedVoiceReaction(reactionId, Created: true), posted);
        var reaction = Assert.Single(_reactions.Items);
        Assert.Equal(reactionId, reaction.Id);
        Assert.Equal(3, reaction.Chapter);
        Assert.Equal(new VoiceContent(TimeSpan.FromSeconds(42)), reaction.Content);
        Assert.Equal(ReactionVisibility.Friends, reaction.Visibility);
        Assert.Equal(Now, reaction.CreatedAt);

        // Le fichier est rangé en entier, depuis le début, même après que sa durée a été lue.
        Assert.Equal(Recording, _voices.Files[reactionId]);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WithoutVisibility_UsesTheAuthorsDefault()
    {
        _author.ChangeDefaultVisibility(ReactionVisibility.Private);

        await Handler().HandleAsync(Command(ReactionId.New()), Cancellation);

        Assert.Equal(ReactionVisibility.Private, Assert.Single(_reactions.Items).Visibility);
    }

    [Fact]
    public async Task Handle_SameVoiceSentAgain_IsRecognised_AndNotPublishedTwice()
    {
        var reactionId = ReactionId.New();
        await Handler().HandleAsync(Command(reactionId), Cancellation);

        var posted = await Handler().HandleAsync(Command(reactionId), Cancellation);

        Assert.Equal(new PostedVoiceReaction(reactionId, Created: false), posted);
        Assert.Single(_reactions.Items);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_IdAlreadyTakenByAnotherReaction_IsAConflict()
    {
        var reactionId = ReactionId.New();
        var reading = _readings.Items.Single();
        _reactions.Add(Reaction.Create(reading, 3, new TextContent("Un texte"), ReactionVisibility.Friends, Now, reactionId));

        await Assert.ThrowsAsync<ConflictException>(() => Handler().HandleAsync(Command(reactionId), Cancellation));
        Assert.Empty(_voices.Files);
    }

    [Fact]
    public async Task Handle_FileThatIsNotARecording_IsRejected_AndNothingIsKept()
    {
        _recordingReader.Duration = null;

        await Assert.ThrowsAsync<InvalidInputException>(() => Handler().HandleAsync(Command(ReactionId.New()), Cancellation));

        Assert.Empty(_reactions.Items);
        Assert.Empty(_voices.Files);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_RecordingLongerThan3Minutes_IsRejected_AndNothingIsKept()
    {
        _recordingReader.Duration = TimeSpan.FromMinutes(3) + TimeSpan.FromSeconds(1);

        await Assert.ThrowsAsync<DomainException>(() => Handler().HandleAsync(Command(ReactionId.New()), Cancellation));

        Assert.Empty(_reactions.Items);
        Assert.Empty(_voices.Files);
    }

    [Fact]
    public async Task Handle_ChapterAlreadyLeftBehind_IsRejected_AndNothingIsKept()
    {
        await Assert.ThrowsAsync<DomainException>(
            () => Handler().HandleAsync(Command(ReactionId.New(), chapter: 1), Cancellation));

        Assert.Empty(_voices.Files);
    }

    [Fact]
    public async Task Handle_ReactionCannotBeSaved_RemovesTheFile()
    {
        var handler = new PostVoiceReactionHandler(
            _users, _readings, _reactions, _voices, _recordingReader, new FailingUnitOfWork(), new FixedTimeProvider(Now));

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(Command(ReactionId.New()), Cancellation));

        Assert.Empty(_voices.Files);
    }

    private PostVoiceReactionHandler Handler() =>
        new(_users, _readings, _reactions, _voices, _recordingReader, _unitOfWork, new FixedTimeProvider(Now));

    private PostVoiceReactionCommand Command(ReactionId reactionId, ReactionVisibility? visibility = null, int chapter = 3) =>
        new(_author.Id, _bookId, chapter, reactionId, new MemoryStream(Recording), visibility);

    private sealed class FailingUnitOfWork : IUnitOfWork
    {
        public Task SaveChangesAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("La base ne répond plus.");
    }
}
