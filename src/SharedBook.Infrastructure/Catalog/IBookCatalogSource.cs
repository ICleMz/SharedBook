using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Catalog;

/// <summary>Un catalogue public en particulier (Google Books, Open Library…).</summary>
internal interface IBookCatalogSource
{
    string Name { get; }

    /// <summary>Un catalogue qui n'est pas configuré (une clé manquante, par exemple) n'est pas interrogé.</summary>
    bool IsEnabled { get; }

    Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken);

    Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken);
}
