using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>L'accès aux livres. L'Application décrit ce dont elle a besoin ; l'Infrastructure l'implémente.</summary>
public interface IBookRepository
{
    Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken);

    Task<Book?> FindAsync(BookId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Book>> ListAsync(IReadOnlyCollection<BookId> ids, CancellationToken cancellationToken);

    Task<Book?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken);

    /// <summary>Parmi ces ISBN, ceux des livres déjà dans SharedBook, avec leur identifiant.</summary>
    Task<IReadOnlyDictionary<Isbn, BookId>> GetIdsByIsbnAsync(
        IReadOnlyCollection<Isbn> isbns,
        CancellationToken cancellationToken);

    void Add(Book book);
}
