using SharedBook.Application.Books;
using SharedBook.Application.Friendships;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur ouvre l'app : ses lectures, celles en cours d'abord.</summary>
public sealed record GetMyReadingsQuery(UserId ReaderId);

/// <param name="FriendsReading">Les amis qui lisent (ou ont lu) le même livre : on n'est pas seul dans ce livre.</param>
/// <param name="Rating">Ma note, si j'ai terminé et noté le livre.</param>
public sealed record MyReading(
    BookDetails Book,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    IReadOnlyList<string> FriendsReading,
    Domain.Readings.Rating? Rating);

public sealed class GetMyReadingsHandler(
    IReadingRepository readings,
    IBookRepository books,
    IFriendshipRepository friendships,
    IUserRepository users)
{
    public async Task<IReadOnlyList<MyReading>> HandleAsync(GetMyReadingsQuery query, CancellationToken cancellationToken)
    {
        var myReadings = await readings.ListByReaderAsync(query.ReaderId, cancellationToken);
        if (myReadings.Count == 0)
        {
            return [];
        }

        List<BookId> bookIds = [.. myReadings.Select(reading => reading.BookId)];
        var booksById = (await books.ListAsync(bookIds, cancellationToken)).ToDictionary(book => book.Id);

        var friendIds = await friendships.GetFriendIdsAsync(query.ReaderId, cancellationToken);
        var friendsReadings = friendIds.Count == 0
            ? []
            : await readings.ListAsync([.. friendIds], bookIds, cancellationToken);
        var friendNames = await users.GetDisplayNamesAsync(
            [.. friendsReadings.Select(reading => reading.UserId).Distinct()],
            cancellationToken);

        return
        [
            .. myReadings
                .OrderBy(reading => reading.IsFinished)
                .ThenByDescending(reading => reading.StartedAt)
                .Select(reading => new MyReading(
                    BookDetails.From(booksById[reading.BookId]),
                    reading.LastFinishedChapter,
                    reading.CurrentChapter,
                    reading.StartedAt,
                    reading.FinishedAt,
                    [
                        .. friendsReadings
                            .Where(friendReading => friendReading.BookId == reading.BookId)
                            .Select(friendReading => friendNames[friendReading.UserId])
                            .Order(StringComparer.CurrentCulture),
                    ],
                    reading.Rating)),
        ];
    }
}
