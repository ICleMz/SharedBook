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

    public void Add(Reading reading) => dbContext.Readings.Add(reading);
}
