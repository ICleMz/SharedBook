using SharedBook.Application.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Users;

/// <summary>L'accès aux utilisateurs.</summary>
public interface IUserRepository
{
    Task<User?> FindAsync(UserId id, CancellationToken cancellationToken);

    Task<User?> FindByFriendCodeAsync(FriendCode friendCode, CancellationToken cancellationToken);

    void Add(User user);

    /// <summary>Les noms affichés de ces utilisateurs, pour présenter leurs réactions.</summary>
    Task<IReadOnlyDictionary<UserId, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<UserId> ids,
        CancellationToken cancellationToken);
}

internal static class UserRepositoryExtensions
{
    /// <summary>La visibilité que cet utilisateur a choisie pour ses réactions, quand il n'en précise pas.</summary>
    public static async Task<ReactionVisibility> GetDefaultVisibilityAsync(
        this IUserRepository users,
        UserId userId,
        CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Cet utilisateur n'existe pas.");

        return user.DefaultVisibility;
    }
}
