using SharedBook.Domain.Users;

namespace SharedBook.Domain.Reactions;

/// <summary>
/// Un lecteur a écouté le vocal d'un ami : c'est ce qui éteint la pastille « nouveau » de ce vocal, pour lui seul.
/// L'auteur, lui, n'en sait rien : SharedBook n'est pas une messagerie, il n'y a pas d'accusé d'écoute.
/// </summary>
/// <remarks>Se crée avec <see cref="Reaction.ListenedBy"/>, qui vérifie qu'il s'agit bien d'un vocal, écouté par un autre que son auteur.</remarks>
public sealed class VoiceListen
{
    internal VoiceListen(ReactionId reactionId, UserId listenerId, DateTimeOffset listenedAt)
    {
        ReactionId = reactionId;
        ListenerId = listenerId;
        ListenedAt = listenedAt;
    }

    public ReactionId ReactionId { get; }

    public UserId ListenerId { get; }

    /// <summary>La première écoute : les suivantes ne changent rien.</summary>
    public DateTimeOffset ListenedAt { get; }
}
