using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class BookRepository(SharedBookDbContext dbContext) : IBookRepository
{
    public Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken) =>
        dbContext.Books.AnyAsync(book => book.Id == id, cancellationToken);
}
