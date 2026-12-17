using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Persistence.Repositories;

// Les éditions sont chargées avec leur livre : EF Core inclut d'office ce qui appartient à une entité (OwnsMany).
internal sealed class BookRepository(SharedBookDbContext dbContext) : IBookRepository
{
    public Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken) =>
        dbContext.Books.AnyAsync(book => book.Id == id, cancellationToken);

    public Task<Book?> FindAsync(BookId id, CancellationToken cancellationToken) =>
        dbContext.Books.SingleOrDefaultAsync(book => book.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Book>> ListAsync(IReadOnlyCollection<BookId> ids, CancellationToken cancellationToken) =>
        await dbContext.Books.Where(book => ids.Contains(book.Id)).ToListAsync(cancellationToken);

    // Profite de la clé de la table des éditions (l'ISBN).
    public Task<Book?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken) =>
        dbContext.Books.SingleOrDefaultAsync(book => book.Editions.Any(edition => edition.Isbn == isbn), cancellationToken);

    // Profite de l'index unique sur l'œuvre.
    public Task<Book?> FindByWorkKeyAsync(WorkKey workKey, CancellationToken cancellationToken) =>
        dbContext.Books.SingleOrDefaultAsync(book => book.WorkKey == workKey, cancellationToken);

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
            .SelectMany(book => book.Editions, (book, edition) => new { edition.Isbn, book.Id })
            .Where(edition => isbns.Contains(edition.Isbn))
            .ToDictionaryAsync(edition => edition.Isbn, edition => edition.Id, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<WorkKey, BookId>> GetIdsByWorkKeyAsync(
        IReadOnlyCollection<WorkKey> workKeys,
        CancellationToken cancellationToken)
    {
        if (workKeys.Count == 0)
        {
            return new Dictionary<WorkKey, BookId>();
        }

        return await dbContext.Books
            .Where(book => book.WorkKey != null && workKeys.Contains(book.WorkKey))
            .Select(book => new { WorkKey = book.WorkKey!, book.Id })
            .ToDictionaryAsync(book => book.WorkKey, book => book.Id, cancellationToken);
    }

    public void Add(Book book) => dbContext.Books.Add(book);
}
