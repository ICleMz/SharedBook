using SharedBook.Domain.Users;

namespace SharedBook.Application.Users;

/// <summary>L'accès aux utilisateurs.</summary>
public interface IUserRepository
{
    Task<User?> FindAsync(UserId id, CancellationToken cancellationToken);

    /// <summary>Les noms affichés de ces utilisateurs, pour présenter leurs réactions.</summary>
    Task<IReadOnlyDictionary<UserId, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<UserId> ids,
        CancellationToken cancellationToken);
}
