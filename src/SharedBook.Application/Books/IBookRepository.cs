using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>L'accès aux livres. L'Application décrit ce dont elle a besoin ; l'Infrastructure l'implémente.</summary>
public interface IBookRepository
{
    Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken);
}
