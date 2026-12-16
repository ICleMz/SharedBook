using SharedBook.Application.Users;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Friendships;

/// <summary>Un lecteur consulte ses amis et ses demandes en cours.</summary>
public sealed record GetFriendsQuery(UserId UserId);

/// <param name="Since">La date de l'amitié, ou celle de la demande si elle est en attente.</param>
public sealed record FriendSummary(UserId UserId, string DisplayName, DateTimeOffset Since);

public sealed record FriendsOverview(
    IReadOnlyList<FriendSummary> Friends,
    IReadOnlyList<FriendSummary> IncomingRequests,
    IReadOnlyList<FriendSummary> OutgoingRequests);

public sealed class GetFriendsHandler(IFriendshipRepository friendships, IUserRepository users)
{
    public async Task<FriendsOverview> HandleAsync(GetFriendsQuery query, CancellationToken cancellationToken)
    {
        var links = await friendships.ListForUserAsync(query.UserId, cancellationToken);

        UserId OtherUser(Friendship friendship) =>
            friendship.RequesterId == query.UserId ? friendship.AddresseeId : friendship.RequesterId;

        var names = await users.GetDisplayNamesAsync([.. links.Select(OtherUser)], cancellationToken);

        FriendSummary Summary(Friendship friendship, DateTimeOffset since) =>
            new(OtherUser(friendship), names[OtherUser(friendship)], since);

        var friends = links
            .Where(link => link.Status == FriendshipStatus.Accepted)
            .Select(link => Summary(link, link.AcceptedAt ?? link.RequestedAt))
            .OrderBy(friend => friend.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var pending = links.Where(link => link.Status == FriendshipStatus.Pending).OrderBy(link => link.RequestedAt).ToList();

        return new FriendsOverview(
            friends,
            IncomingRequests: [.. pending.Where(link => link.AddresseeId == query.UserId).Select(link => Summary(link, link.RequestedAt))],
            OutgoingRequests: [.. pending.Where(link => link.RequesterId == query.UserId).Select(link => Summary(link, link.RequestedAt))]);
    }
}
