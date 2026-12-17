using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class BookRepository(SharedBookDbContext dbContext) : IBookRepository
{
    public Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken) =>
        dbContext.Books.AnyAsync(book => book.Id == id, cancellationToken);

    public Task<Book?> FindAsync(BookId id, CancellationToken cancellationToken) =>
        dbContext.Books.SingleOrDefaultAsync(book => book.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Book>> ListAsync(IReadOnlyCollection<BookId> ids, CancellationToken cancellationToken) =>
        await dbContext.Books.Where(book => ids.Contains(book.Id)).ToListAsync(cancellationToken);

    // Profite de l'index unique sur l'ISBN.
    public Task<Book?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken) =>
        dbContext.Books.SingleOrDefaultAsync(book => book.Isbn == isbn, cancellationToken);

    public async Task<IReadOnlyDictionary<Isbn, BookId>> GetIdsByIsbnAsync(
        IReadOnlyCollection<Isbn> isbns,
        CancellationToken cancellationToken)
    {
        if (isbns.Count == 0)
        {
            return new Dictionary<Isbn, BookId>();
        }

        // On ne lit que les deux colonnes utiles, pas les livres entiers.
        return await dbContext.Books
            .Where(book => book.Isbn != null && isbns.Contains(book.Isbn))
            .Select(book => new { Isbn = book.Isbn!, book.Id })
            .ToDictionaryAsync(book => book.Isbn, book => book.Id, cancellationToken);
    }

    public void Add(Book book) => dbContext.Books.Add(book);
}
