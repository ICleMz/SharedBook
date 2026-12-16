using SharedBook.Domain.Users;

namespace SharedBook.Application.Friendships;

/// <summary>L'accès aux amitiés.</summary>
public interface IFriendshipRepository
{
    /// <summary>Les amis de cet utilisateur : seules les demandes acceptées comptent.</summary>
    Task<IReadOnlySet<UserId>> GetFriendIdsAsync(UserId userId, CancellationToken cancellationToken);
}
