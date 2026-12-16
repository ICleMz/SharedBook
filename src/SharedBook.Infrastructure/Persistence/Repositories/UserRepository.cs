using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Users;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class UserRepository(SharedBookDbContext dbContext) : IUserRepository
{
    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    // Profite de l'index unique sur le code ami.
    public Task<User?> FindByFriendCodeAsync(FriendCode friendCode, CancellationToken cancellationToken) =>
        dbContext.Users.SingleOrDefaultAsync(user => user.FriendCode == friendCode, cancellationToken);

    public void Add(User user) => dbContext.Users.Add(user);

    public async Task<IReadOnlyDictionary<UserId, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<UserId> ids,
        CancellationToken cancellationToken) =>
        // On ne lit que les deux colonnes utiles, pas l'utilisateur entier.
        await dbContext.Users
            .Where(user => ids.Contains(user.Id))
            .Select(user => new { user.Id, user.DisplayName })
            .ToDictionaryAsync(user => user.Id, user => user.DisplayName, cancellationToken);
}
