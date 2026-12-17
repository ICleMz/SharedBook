using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Domain.Reactions;
using SharedBook.Infrastructure.Voices;

namespace SharedBook.Api.IntegrationTests.Voices;

/// <summary>Le rangement des vocaux, dans l'émulateur du stockage Azure (Azurite) démarré par la fixture.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class BlobVoiceStoreTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private readonly BlobVoiceStore _store = new(database.CreateVoicesContainerClient());

    [Fact]
    public async Task Save_ThenOpen_GivesBackTheSameFile()
    {
        var reactionId = ReactionId.New();
        var recording = TestRecordings.M4a(TimeSpan.FromSeconds(12));

        await _store.SaveAsync(reactionId, new MemoryStream(recording), Cancellation);

        Assert.Equal(recording, await ReadAsync(reactionId));
    }

    [Fact]
    public async Task Save_SameReactionTwice_ReplacesTheFile()
    {
        var reactionId = ReactionId.New();
        await _store.SaveAsync(reactionId, new MemoryStream(TestRecordings.M4a(TimeSpan.FromSeconds(12))), Cancellation);
        var second = TestRecordings.M4a(TimeSpan.FromSeconds(30));

        await _store.SaveAsync(reactionId, new MemoryStream(second), Cancellation);

        Assert.Equal(second, await ReadAsync(reactionId));
    }

    [Fact]
    public async Task Open_UnknownVoice_IsNull() =>
        Assert.Null(await _store.OpenAsync(ReactionId.New(), Cancellation));

    [Fact]
    public async Task Delete_RemovesTheFile_AndAcceptsAMissingOne()
    {
        var reactionId = ReactionId.New();
        await _store.SaveAsync(reactionId, new MemoryStream(TestRecordings.M4a(TimeSpan.FromSeconds(5))), Cancellation);

        await _store.DeleteAsync(reactionId, Cancellation);
        await _store.DeleteAsync(reactionId, Cancellation);

        Assert.Null(await _store.OpenAsync(reactionId, Cancellation));
    }

    [Fact]
    public async Task Save_CreatesTheContainerIfItDoesNotExistYet()
    {
        var container = database.CreateVoicesContainerClient($"voices-{Guid.NewGuid():N}");
        var store = new BlobVoiceStore(container);

        await store.SaveAsync(ReactionId.New(), new MemoryStream(TestRecordings.M4a(TimeSpan.FromSeconds(5))), Cancellation);

        Assert.True(await container.ExistsAsync(Cancellation));
        await container.DeleteAsync(cancellationToken: Cancellation);
    }

    private async Task<byte[]> ReadAsync(ReactionId reactionId)
    {
        await using var stream = await _store.OpenAsync(reactionId, Cancellation);
        Assert.NotNull(stream);

        using var copy = new MemoryStream();
        await stream.CopyToAsync(copy, Cancellation);
        return copy.ToArray();
    }
}
