using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>Un livre tel que le décrit un catalogue public. Il n'est pas forcément déjà dans SharedBook.</summary>
public sealed record CatalogBook(
    Isbn Isbn,
    string Title,
    IReadOnlyList<string> Authors,
    string? Summary,
    Uri? CoverUrl);

/// <summary>
/// Les catalogues publics de livres (Google Books, Open Library). L'Application ne sait pas lesquels sont interrogés,
/// ni dans quel ordre : c'est l'affaire de l'Infrastructure.
/// </summary>
public interface IBookCatalog
{
    /// <summary>
    /// Cherche des livres par titre, auteur… Seuls les livres qui ont un ISBN sont renvoyés : c'est par lui qu'on les ajoute.
    /// Lève une CatalogUnavailableException si aucun catalogue ne répond.
    /// </summary>
    Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken);

    /// <summary>Le livre qui porte cet ISBN, ou null si aucun catalogue ne le connaît.</summary>
    Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken);
}
