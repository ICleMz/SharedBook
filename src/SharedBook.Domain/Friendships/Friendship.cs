using SharedBook.Domain.Common;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Friendships;

/// <summary>
/// Une amitié entre deux utilisateurs. Elle est réciproque : l'un demande, l'autre accepte.
/// Refuser une demande ou retirer un ami revient simplement à supprimer l'amitié.
/// </summary>
/// <remarks>
/// Empêcher deux demandes entre les mêmes personnes demande de connaître toutes les amitiés existantes :
/// ce sera vérifié par la couche Application, et garanti par la base de données.
/// </remarks>
public sealed class Friendship
{
    private Friendship(FriendshipId id, UserId requesterId, UserId addresseeId, DateTimeOffset requestedAt)
    {
        Id = id;
        RequesterId = requesterId;
        AddresseeId = addresseeId;
        RequestedAt = requestedAt;
        Status = FriendshipStatus.Pending;
    }

    public FriendshipId Id { get; }

    /// <summary>Celui qui a envoyé la demande.</summary>
    public UserId RequesterId { get; }

    /// <summary>Celui qui l'a reçue.</summary>
    public UserId AddresseeId { get; }

    public FriendshipStatus Status { get; private set; }

    public DateTimeOffset RequestedAt { get; }

    public DateTimeOffset? AcceptedAt { get; private set; }

    public static Friendship Request(UserId requesterId, UserId addresseeId, DateTimeOffset now)
    {
        if (requesterId == addresseeId)
        {
            throw new DomainException("On ne peut pas s'ajouter soi-même en ami.");
        }

        return new Friendship(FriendshipId.New(), requesterId, addresseeId, now);
    }

    public void Accept(UserId acceptedBy, DateTimeOffset now)
    {
        if (acceptedBy != AddresseeId)
        {
            throw new DomainException("Seule la personne qui a reçu la demande peut l'accepter.");
        }

        if (Status == FriendshipStatus.Accepted)
        {
            throw new DomainException("Cette demande est déjà acceptée.");
        }

        Status = FriendshipStatus.Accepted;
        AcceptedAt = now;
    }

    /// <summary>Indique si cette amitié relie ces deux utilisateurs, dans un sens ou dans l'autre.</summary>
    public bool IsBetween(UserId user, UserId otherUser) =>
        (RequesterId == user && AddresseeId == otherUser) ||
        (RequesterId == otherUser && AddresseeId == user);
}
