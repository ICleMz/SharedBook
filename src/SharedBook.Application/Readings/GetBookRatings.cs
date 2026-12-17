using SharedBook.Application.Friendships;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur regarde les notes d'un livre.</summary>
public sealed record GetBookRatingsQuery(UserId ViewerId, BookId BookId);

/// <summary>La note d'un ami : chaque note n'est visible que des amis de son auteur.</summary>
public sealed record FriendRating(string Name, Rating Rating);

/// <summary>
/// Les notes d'un livre telles qu'un lecteur peut les voir : la moyenne publique (anonyme), sa propre note,
/// et celles de ses amis. Les notes des autres lecteurs ne sont jamais montrées une à une.
/// </summary>
public sealed record BookRatings(RatingSummary Summary, Rating? Mine, IReadOnlyList<FriendRating> Friends);

public sealed class GetBookRatingsHandler(
    IReadingRepository readings,
    IFriendshipRepository friendships,
    IUserRepository users)
{
    public async Task<BookRatings> HandleAsync(GetBookRatingsQuery query, CancellationToken cancellationToken)
    {
        var summary = await readings.GetRatingSummaryAsync(query.BookId, cancellationToken);
        var mine = (await readings.FindAsync(query.ViewerId, query.BookId, cancellationToken))?.Rating;

        var friendIds = await friendships.GetFriendIdsAsync(query.ViewerId, cancellationToken);
        var ratedByFriends = friendIds.Count == 0
            ? []
            : (await readings.ListAsync([.. friendIds], [query.BookId], cancellationToken))
                .Where(reading => reading.Rating is not null)
                .ToList();

        var names = await users.GetDisplayNamesAsync([.. ratedByFriends.Select(reading => reading.UserId)], cancellationToken);

        return new BookRatings(
            summary,
            mine,
            [
                .. ratedByFriends
                    .Select(reading => new FriendRating(names[reading.UserId], reading.Rating!))
                    .OrderBy(rating => rating.Name, StringComparer.CurrentCulture),
            ]);
    }
}
