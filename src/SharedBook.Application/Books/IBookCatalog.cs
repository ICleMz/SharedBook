using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>
/// Une édition telle que la décrit un catalogue public. Elle n'est pas forcément déjà dans SharedBook.
/// <paramref name="WorkKey"/> désigne son œuvre, quand le catalogue la connaît (Open Library, oui ; Google Books, non).
/// </summary>
public sealed record CatalogBook(
    Isbn Isbn,
    string Title,
    IReadOnlyList<string> Authors,
    string? Summary,
    Uri? CoverUrl,
    WorkKey? WorkKey = null);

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

    /// <summary>
    /// L'édition qui porte cet ISBN, avec son œuvre si un catalogue la connaît ; null si aucun catalogue ne connaît l'ISBN.
    /// </summary>
    Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken);
}
