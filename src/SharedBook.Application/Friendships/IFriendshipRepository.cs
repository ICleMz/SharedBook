using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Friendships;

/// <summary>L'accès aux amitiés.</summary>
public interface IFriendshipRepository
{
    /// <summary>Les amis de cet utilisateur : seules les demandes acceptées comptent.</summary>
    Task<IReadOnlySet<UserId>> GetFriendIdsAsync(UserId userId, CancellationToken cancellationToken);

    /// <summary>Le lien entre ces deux utilisateurs (demande ou amitié), quel que soit son sens, ou null s'il n'y en a pas.</summary>
    Task<Friendship?> FindBetweenAsync(UserId user, UserId otherUser, CancellationToken cancellationToken);

    /// <summary>Tous les liens de cet utilisateur : amitiés, demandes reçues, demandes envoyées.</summary>
    Task<IReadOnlyList<Friendship>> ListForUserAsync(UserId userId, CancellationToken cancellationToken);

    void Add(Friendship friendship);

    void Remove(Friendship friendship);
}
