using SharedBook.Application.Reactions;
using SharedBook.Domain.Reactions;

namespace SharedBook.Application.Tests.Fakes;

/// <summary>Les vocaux rangés en mémoire, par identifiant de réaction.</summary>
internal sealed class InMemoryVoiceStore : IVoiceStore
{
    public Dictionary<ReactionId, byte[]> Files { get; } = [];

    public Task SaveAsync(ReactionId reactionId, Stream recording, CancellationToken cancellationToken)
    {
        using var copy = new MemoryStream();
        recording.CopyTo(copy);
        Files[reactionId] = copy.ToArray();
        return Task.CompletedTask;
    }

    public Task<Stream?> OpenAsync(ReactionId reactionId, CancellationToken cancellationToken) =>
        Task.FromResult<Stream?>(Files.TryGetValue(reactionId, out var file) ? new MemoryStream(file) : null);

    public Task DeleteAsync(ReactionId reactionId, CancellationToken cancellationToken)
    {
        Files.Remove(reactionId);
        return Task.CompletedTask;
    }
}

/// <summary>Un lecteur de fichiers audio qui donne la durée qu'on lui a dite (null : fichier illisible).</summary>
internal sealed class FakeVoiceRecordingReader : IVoiceRecordingReader
{
    public TimeSpan? Duration { get; set; } = TimeSpan.FromSeconds(42);

    public TimeSpan? ReadDuration(Stream recording)
    {
        // Comme le vrai lecteur, il parcourt le fichier : le cas d'usage doit revenir au début avant de le ranger.
        recording.Seek(0, SeekOrigin.End);
        return Duration;
    }
}
