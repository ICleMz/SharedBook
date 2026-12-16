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
}
