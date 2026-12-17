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
/// Écouter un vocal suit la même règle que le voir : il faut être ami de l'auteur et avoir terminé son chapitre
/// (ou avoir choisi de tout voir). Sinon, il est « introuvable ».
/// </summary>
public sealed class ListenToVoiceHandlerTests
{
    private static readonly byte[] Recording = [1, 2, 3];

    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryReactionRepository _reactions = new();
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly InMemoryVoiceListenRepository _listens = new();
    private readonly InMemoryVoiceStore _voices = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly GetVoiceRecordingHandler _getRecording;
    private readonly MarkVoiceListenedHandler _markListened;

    // Manon a laissé un vocal au chapitre 3. Léa est son amie, Chloé ne l'est pas.
    private readonly User _lea;
    private readonly User _manon;
    private readonly User _chloe;
    private readonly BookId _bookId = BookId.New();
    private readonly Reaction _voice;

    public ListenToVoiceHandlerTests()
    {
        var audibleVoices = new AudibleVoices(_reactions, _readings, _friendships);
        _getRecording = new GetVoiceRecordingHandler(audibleVoices, _voices);
        _markListened = new MarkVoiceListenedHandler(audibleVoices, _listens, _unitOfWork, new FixedTimeProvider(Now));

        _lea = _users.Add(User.Create("Léa"));
        _manon = _users.Add(User.Create("Manon"));
        _chloe = _users.Add(User.Create("Chloé"));
        _friendships.AddFriends(_lea.Id, _manon.Id);

        var manonsReading = ReadingAt(_manon.Id, _bookId, lastFinishedChapter: 2);
        _readings.Add(manonsReading);
        _voice = Reaction.Create(manonsReading, 3, new VoiceContent(TimeSpan.FromSeconds(30)), ReactionVisibility.Friends, Now);
        _reactions.Add(_voice);
        _voices.Files[_voice.Id] = Recording;
    }

    [Fact]
    public async Task GetRecording_FriendWhoFinishedTheChapter_GetsTheFile()
    {
        _readings.Add(ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 3));

        Assert.Equal(Recording, await GetRecordingAsync(_lea));
    }

    [Fact]
    public async Task GetRecording_TheAuthor_GetsTheirOwnFile() =>
        Assert.Equal(Recording, await GetRecordingAsync(_manon));

    [Fact]
    public async Task GetRecording_FriendInEverythingMode_GetsTheFileBeforeTheChapter()
    {
        _readings.Add(ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 1, ReadingMode.Everything));

        Assert.Equal(Recording, await GetRecordingAsync(_lea));
    }

    [Fact]
    public async Task GetRecording_FriendWhoHasNotFinishedTheChapter_CannotHearItYet()
    {
        // En mode Repères, Léa sait qu'un vocal l'attend au chapitre 3 : elle ne l'entend qu'en y arrivant.
        _readings.Add(ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 2));

        await Assert.ThrowsAsync<NotFoundException>(() => GetRecordingAsync(_lea));
    }

    [Fact]
    public async Task GetRecording_NotAFriend_CannotHearIt()
    {
        _readings.Add(ReadingAt(_chloe.Id, _bookId, lastFinishedChapter: 3));

        await Assert.ThrowsAsync<NotFoundException>(() => GetRecordingAsync(_chloe));
    }

    [Fact]
    public async Task GetRecording_ATextReaction_IsNotAVoice()
    {
        var manonsReading = _readings.Items.Single(reading => reading.UserId == _manon.Id);
        var text = Reaction.Create(manonsReading, 3, new TextContent("Quel chapitre !"), ReactionVisibility.Friends, Now);
        _reactions.Add(text);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _getRecording.HandleAsync(new GetVoiceRecordingQuery(_manon.Id, text.Id), Cancellation));
    }

    [Fact]
    public async Task MarkListened_RemembersTheFirstListenOnly()
    {
        _readings.Add(ReadingAt(_lea.Id, _bookId, lastFinishedChapter: 3));

        await MarkListenedAsync(_lea);
        await MarkListenedAsync(_lea);

        var listen = Assert.Single(_listens.Items);
        Assert.Equal(_voice.Id, listen.ReactionId);
        Assert.Equal(_lea.Id, listen.ListenerId);
        Assert.Equal(Now, listen.ListenedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task MarkListened_ByTheAuthor_ChangesNothing()
    {
        await MarkListenedAsync(_manon);

        Assert.Empty(_listens.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task MarkListened_ByAReaderWhoCannotHearIt_IsNotFound()
    {
        _readings.Add(ReadingAt(_chloe.Id, _bookId, lastFinishedChapter: 3));

        await Assert.ThrowsAsync<NotFoundException>(() => MarkListenedAsync(_chloe));
        Assert.Empty(_listens.Items);
    }

    private async Task<byte[]> GetRecordingAsync(User listener)
    {
        await using var stream = await _getRecording.HandleAsync(new GetVoiceRecordingQuery(listener.Id, _voice.Id), Cancellation);
        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, Cancellation);
        return copy.ToArray();
    }

    private Task MarkListenedAsync(User listener) =>
        _markListened.HandleAsync(new MarkVoiceListenedCommand(listener.Id, _voice.Id), Cancellation);
}
