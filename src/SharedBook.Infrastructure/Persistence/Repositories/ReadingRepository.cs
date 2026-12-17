using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Readings;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class ReadingRepository(SharedBookDbContext dbContext) : IReadingRepository
{
    public Task<Reading?> FindAsync(UserId readerId, BookId bookId, CancellationToken cancellationToken) =>
        dbContext.Readings.SingleOrDefaultAsync(
            reading => reading.UserId == readerId && reading.BookId == bookId,
            cancellationToken);

    public async Task<IReadOnlyList<Reading>> ListByReaderAsync(UserId readerId, CancellationToken cancellationToken) =>
        await dbContext.Readings.Where(reading => reading.UserId == readerId).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Reading>> ListAsync(
        IReadOnlyCollection<UserId> readerIds,
        IReadOnlyCollection<BookId> bookIds,
        CancellationToken cancellationToken) =>
        await dbContext.Readings
            .Where(reading => readerIds.Contains(reading.UserId) && bookIds.Contains(reading.BookId))
            .ToListAsync(cancellationToken);

    /// <summary>
    /// Le calcul se fait dans la base (un GROUP BY) : seuls le nombre de notes et leur somme reviennent,
    /// pas les lectures. La règle d'affichage (à partir de 3 notes, une décimale) reste dans le Domain.
    /// </summary>
    public async Task<IReadOnlyDictionary<BookId, RatingSummary>> GetRatingSummariesAsync(
        IReadOnlyCollection<BookId> bookIds,
        CancellationToken cancellationToken)
    {
        if (bookIds.Count == 0)
        {
            return new Dictionary<BookId, RatingSummary>();
        }

        var totals = await dbContext.Readings
            .Where(reading => bookIds.Contains(reading.BookId) && reading.Rating != null)
            .GroupBy(reading => reading.BookId)
            .Select(group => new { BookId = group.Key, Count = group.Count(), Total = group.Sum(reading => reading.Rating!.Stars) })
            .ToListAsync(cancellationToken);

        return totals.ToDictionary(total => total.BookId, total => RatingSummary.From(total.Count, total.Total));
    }

    public void Add(Reading reading) => dbContext.Readings.Add(reading);
}
