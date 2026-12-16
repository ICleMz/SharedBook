using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Friendships;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class FriendshipRepository(SharedBookDbContext dbContext) : IFriendshipRepository
{
    public async Task<IReadOnlySet<UserId>> GetFriendIdsAsync(UserId userId, CancellationToken cancellationToken)
    {
        // Une amitié se lit dans les deux sens : mon ami est « l'autre », que j'aie envoyé la demande ou non.
        var friendIds = await dbContext.Friendships
            .Where(friendship => friendship.Status == FriendshipStatus.Accepted
                && (friendship.RequesterId == userId || friendship.AddresseeId == userId))
            .Select(friendship => friendship.RequesterId == userId ? friendship.AddresseeId : friendship.RequesterId)
            .ToListAsync(cancellationToken);

        return friendIds.ToHashSet();
    }

    public Task<Friendship?> FindBetweenAsync(UserId user, UserId otherUser, CancellationToken cancellationToken) =>
        dbContext.Friendships.SingleOrDefaultAsync(
            friendship => (friendship.RequesterId == user && friendship.AddresseeId == otherUser)
                || (friendship.RequesterId == otherUser && friendship.AddresseeId == user),
            cancellationToken);

    public async Task<IReadOnlyList<Friendship>> ListForUserAsync(UserId userId, CancellationToken cancellationToken) =>
        await dbContext.Friendships
            .Where(friendship => friendship.RequesterId == userId || friendship.AddresseeId == userId)
            .ToListAsync(cancellationToken);

    public void Add(Friendship friendship) => dbContext.Friendships.Add(friendship);

    public void Remove(Friendship friendship) => dbContext.Friendships.Remove(friendship);
}
