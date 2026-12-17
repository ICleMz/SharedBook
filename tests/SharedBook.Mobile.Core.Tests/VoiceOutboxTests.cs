using System.Net;
using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Voices;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>La file d'attente des vocaux : un vocal publié par le lecteur ne doit jamais être perdu.</summary>
public sealed class VoiceOutboxTests : IDisposable
{
    private readonly FakeApiClient _api = new();
    private readonly TestVoices _voices;
    private readonly Guid _bookId = Guid.NewGuid();

    public VoiceOutboxTests() => _voices = new TestVoices(_api, TimeProvider.System);

    private VoiceOutbox Outbox => _voices.Outbox;

    public void Dispose() => _voices.Dispose();

    [Fact]
    public async Task Send_PublishesTheVoice_ThenForgetsIt()
    {
        var voice = await EnqueueAsync(chapter: 5, ReactionVisibility.Private);

        var remaining = await Outbox.SendPendingAsync(cancellationToken: Cancellation);

        Assert.Empty(remaining);
        Assert.Empty(await Outbox.ListAsync());
        var posted = Assert.Single(_api.PostedVoices);
        Assert.Equal((_bookId, 5, voice.Id, ReactionVisibility.Private), (posted.BookId, posted.Chapter, posted.ReactionId, posted.Visibility));
        Assert.Equal(FakeVoiceRecorder.Sound, posted.Recording);
    }

    [Fact]
    public async Task Enqueue_MovesTheRecordingIntoTheQueue()
    {
        var recording = _voices.Record();

        await Outbox.EnqueueAsync(Voice(), recording);

        Assert.False(File.Exists(recording));
        Assert.Single(await Outbox.ListAsync());
    }

    [Fact]
    public async Task Send_WithoutNetwork_KeepsTheVoice_ThenSendsItWhenTheNetworkIsBack()
    {
        var voice = await EnqueueAsync();
        _api.VoiceFailure = new HttpRequestException("Pas de réseau");

        var waiting = await Outbox.SendPendingAsync(cancellationToken: Cancellation);

        Assert.Equal(voice.Id, Assert.Single(waiting).Id);
        Assert.False(waiting[0].IsRejected);

        _api.VoiceFailure = null;
        Assert.Empty(await Outbox.SendPendingAsync(cancellationToken: Cancellation));
        Assert.Equal(voice.Id, Assert.Single(_api.PostedVoices).ReactionId);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.Unauthorized)] // la session a expiré : l'app va redemander la connexion
    public async Task Send_ApiTemporarilyUnavailable_KeepsTheVoiceForLater(HttpStatusCode status)
    {
        await EnqueueAsync();
        _api.VoiceFailure = new ApiException(status, "Réessaie plus tard.");

        var waiting = Assert.Single(await Outbox.SendPendingAsync(cancellationToken: Cancellation));

        Assert.False(waiting.IsRejected);
    }

    [Fact]
    public async Task Send_RefusedByTheApi_KeepsTheVoiceAside_AndStopsSendingIt()
    {
        await EnqueueAsync();
        _api.VoiceFailure = new ApiException(HttpStatusCode.BadRequest, "Ce fichier n'est pas un enregistrement audio lisible.");

        var refused = Assert.Single(await Outbox.SendPendingAsync(cancellationToken: Cancellation));
        _api.VoiceFailure = null;
        await Outbox.SendPendingAsync(cancellationToken: Cancellation);

        Assert.Equal("Ce fichier n'est pas un enregistrement audio lisible.", refused.RejectedReason);
        Assert.Empty(_api.PostedVoices);
        Assert.True(Assert.Single(await Outbox.ListAsync()).IsRejected);
    }

    [Fact]
    public async Task Send_PublishesTheVoicesInTheOrderTheyWereRecorded()
    {
        var later = await EnqueueAsync(chapter: 6, recordedAt: Now.AddMinutes(10));
        var earlier = await EnqueueAsync(chapter: 5, recordedAt: Now);

        await Outbox.SendPendingAsync(cancellationToken: Cancellation);

        Assert.Equal([earlier.Id, later.Id], _api.PostedVoices.Select(posted => posted.ReactionId));
    }

    [Fact]
    public async Task Send_ForOneBook_LeavesTheOtherBooksVoices()
    {
        var otherBook = Guid.NewGuid();
        await EnqueueAsync();
        await Outbox.EnqueueAsync(Voice() with { BookId = otherBook }, _voices.Record());

        await Outbox.SendPendingAsync(_bookId, Cancellation);

        Assert.Equal(_bookId, Assert.Single(_api.PostedVoices).BookId);
        Assert.Equal(otherBook, Assert.Single(await Outbox.ListAsync()).BookId);
    }

    [Fact]
    public async Task Send_AnotherAccountsVoices_WaitForItsReturn()
    {
        await Outbox.EnqueueAsync(Voice() with { AuthorId = Guid.NewGuid() }, _voices.Record());

        var remaining = await Outbox.SendPendingAsync(cancellationToken: Cancellation);

        Assert.Empty(_api.PostedVoices);
        Assert.Empty(remaining); // ce n'est pas à l'utilisateur connecté de s'en soucier
        Assert.Single(await Outbox.ListAsync());
    }

    [Fact]
    public async Task List_IgnoresARecordThatCannotBeRead()
    {
        await EnqueueAsync();
        await File.WriteAllTextAsync(Path.Combine(_voices.Folders.Data, "voice-outbox", "abimee.json"), "{ pas du JSON", Cancellation);

        Assert.Single(await Outbox.ListAsync());
    }

    private PendingVoice Voice(int chapter = 5, ReactionVisibility visibility = ReactionVisibility.Friends, DateTimeOffset? recordedAt = null) =>
        new(Guid.CreateVersion7(), _api.Me.Id, _bookId, chapter, visibility, recordedAt ?? Now);

    private async Task<PendingVoice> EnqueueAsync(
        int chapter = 5,
        ReactionVisibility visibility = ReactionVisibility.Friends,
        DateTimeOffset? recordedAt = null)
    {
        var voice = Voice(chapter, visibility, recordedAt);
        await Outbox.EnqueueAsync(voice, _voices.Record());
        return voice;
    }
}
