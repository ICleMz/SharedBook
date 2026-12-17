using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>L'accès aux livres. L'Application décrit ce dont elle a besoin ; l'Infrastructure l'implémente.</summary>
public interface IBookRepository
{
    Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken);

    Task<Book?> FindAsync(BookId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Book>> ListAsync(IReadOnlyCollection<BookId> ids, CancellationToken cancellationToken);

    /// <summary>Le livre dont une édition porte cet ISBN.</summary>
    Task<Book?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken);

    /// <summary>Le livre de cette œuvre.</summary>
    Task<Book?> FindByWorkKeyAsync(WorkKey workKey, CancellationToken cancellationToken);

    /// <summary>Parmi ces ISBN, ceux des éditions déjà dans SharedBook, avec l'identifiant de leur livre.</summary>
    Task<IReadOnlyDictionary<Isbn, BookId>> GetIdsByIsbnAsync(
        IReadOnlyCollection<Isbn> isbns,
        CancellationToken cancellationToken);

    /// <summary>Parmi ces œuvres, celles déjà dans SharedBook, avec l'identifiant de leur livre.</summary>
    Task<IReadOnlyDictionary<WorkKey, BookId>> GetIdsByWorkKeyAsync(
        IReadOnlyCollection<WorkKey> workKeys,
        CancellationToken cancellationToken);

    void Add(Book book);
}
