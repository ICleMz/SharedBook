using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>
/// Le rangement des fichiers audio des vocaux, hors de la base : un fichier par réaction, retrouvé par son identifiant.
/// </summary>
public interface IVoiceStore
{
    /// <summary>Range l'enregistrement de ce vocal. Un fichier déjà rangé sous cet identifiant est remplacé.</summary>
    Task SaveAsync(ReactionId reactionId, Stream recording, CancellationToken cancellationToken);

    /// <summary>L'enregistrement de ce vocal, ou null s'il n'existe pas. L'appelant ferme le flux.</summary>
    Task<Stream?> OpenAsync(ReactionId reactionId, CancellationToken cancellationToken);

    /// <summary>Supprime l'enregistrement de ce vocal, s'il existe.</summary>
    Task DeleteAsync(ReactionId reactionId, CancellationToken cancellationToken);
}

/// <summary>
/// Lit la durée d'un enregistrement dans le fichier lui-même : on ne croit pas l'app sur parole.
/// </summary>
public interface IVoiceRecordingReader
{
    /// <summary>
    /// La durée de l'enregistrement, ou null si ce n'est pas un fichier audio reconnu.
    /// Le flux doit permettre de se déplacer (Seek) ; sa position n'est pas remise au début.
    /// </summary>
    TimeSpan? ReadDuration(Stream recording);
}

/// <summary>Les vocaux écoutés : ce qui éteint leur pastille « nouveau ».</summary>
public interface IVoiceListenRepository
{
    void Add(VoiceListen listen);

    /// <summary>Parmi ces réactions, celles que ce lecteur a déjà écoutées.</summary>
    Task<IReadOnlySet<ReactionId>> ListListenedAsync(
        UserId listenerId,
        IReadOnlyCollection<ReactionId> reactionIds,
        CancellationToken cancellationToken);
}

internal static class VoiceListenRepositoryExtensions
{
    /// <summary>
    /// Les vocaux d'amis que ce lecteur n'a pas encore écoutés, parmi ces réactions.
    /// Une seule requête, et seulement s'il y a des vocaux d'amis à vérifier.
    /// </summary>
    public static async Task<IReadOnlySet<ReactionId>> ListUnheardAsync(
        this IVoiceListenRepository listens,
        UserId viewerId,
        IEnumerable<Reaction> reactions,
        CancellationToken cancellationToken)
    {
        var friendsVoices = reactions
            .Where(reaction => reaction.IsUnheardBy(viewerId, hasListened: false))
            .Select(reaction => reaction.Id)
            .ToList();

        if (friendsVoices.Count == 0)
        {
            return new HashSet<ReactionId>();
        }

        var listened = await listens.ListListenedAsync(viewerId, friendsVoices, cancellationToken);
        return friendsVoices.Where(id => !listened.Contains(id)).ToHashSet();
    }
}
