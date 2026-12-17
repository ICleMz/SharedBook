using SharedBook.Application.Common;
using SharedBook.Application.Friendships;
using SharedBook.Application.Readings;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>Un lecteur veut écouter un vocal : son fichier audio, s'il a le droit de l'entendre.</summary>
public sealed record GetVoiceRecordingQuery(UserId ListenerId, ReactionId ReactionId);

/// <summary>Un lecteur a écouté un vocal : sa pastille « nouveau » s'éteint.</summary>
public sealed record MarkVoiceListenedCommand(UserId ListenerId, ReactionId ReactionId);

public sealed class GetVoiceRecordingHandler(AudibleVoices audibleVoices, IVoiceStore voices)
{
    /// <summary>Le fichier audio. L'appelant ferme le flux.</summary>
    public async Task<Stream> HandleAsync(GetVoiceRecordingQuery query, CancellationToken cancellationToken)
    {
        var voice = await audibleVoices.GetAsync(query.ListenerId, query.ReactionId, cancellationToken);

        return await voices.OpenAsync(voice.Id, cancellationToken)
            ?? throw new NotFoundException("L'enregistrement de ce vocal est introuvable.");
    }
}

public sealed class MarkVoiceListenedHandler(
    AudibleVoices audibleVoices,
    IVoiceListenRepository listens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>On peut le signaler autant de fois qu'on veut : seule la première écoute est retenue.</summary>
    public async Task HandleAsync(MarkVoiceListenedCommand command, CancellationToken cancellationToken)
    {
        var voice = await audibleVoices.GetAsync(command.ListenerId, command.ReactionId, cancellationToken);

        // Son propre vocal n'a pas de pastille ; un vocal déjà écouté n'en a plus.
        var alreadyListened = await listens.ListListenedAsync(command.ListenerId, [voice.Id], cancellationToken);
        if (!voice.IsUnheardBy(command.ListenerId, hasListened: alreadyListened.Contains(voice.Id)))
        {
            return;
        }

        listens.Add(voice.ListenedBy(command.ListenerId, timeProvider.GetUtcNow()));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}

/// <summary>
/// Retrouve un vocal que le lecteur a le droit d'entendre, selon la règle de visibilité du Domain.
/// Sinon, il est « introuvable » : on ne révèle pas qu'il existe, ni à quel chapitre il se trouve.
/// </summary>
public sealed class AudibleVoices(
    IReactionRepository reactions,
    IReadingRepository readings,
    IFriendshipRepository friendships)
{
    public async Task<Reaction> GetAsync(UserId listenerId, ReactionId reactionId, CancellationToken cancellationToken)
    {
        var reaction = await reactions.FindAsync(reactionId, cancellationToken);
        if (reaction is null || !reaction.IsVoice)
        {
            throw NotFound();
        }

        var listenerReading = await readings.FindAsync(listenerId, reaction.BookId, cancellationToken);
        var friendIds = await friendships.GetFriendIdsAsync(listenerId, cancellationToken);

        return reaction.IsVisibleTo(listenerId, listenerReading, viewerIsFriendOfAuthor: friendIds.Contains(reaction.AuthorId))
            ? reaction
            : throw NotFound();
    }

    private static NotFoundException NotFound() => new("Ce vocal est introuvable.");
}
