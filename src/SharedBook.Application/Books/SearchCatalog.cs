using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>Un lecteur cherche un livre par son titre, son auteur…</summary>
public sealed record SearchCatalogQuery(string Text);

/// <summary>Un résultat de recherche. S'il est déjà dans SharedBook, on donne son identifiant : pas besoin de l'ajouter.</summary>
public sealed record CatalogSearchResult(CatalogBook Book, BookId? ExistingBookId);

public sealed class SearchCatalogHandler(IBookCatalog catalog, IBookRepository books)
{
    /// <summary>En dessous, la recherche ramènerait n'importe quoi : on ne dérange pas les catalogues.</summary>
    public const int MinimumLength = 2;

    public const int MaximumLength = 200;

    public async Task<IReadOnlyList<CatalogSearchResult>> HandleAsync(
        SearchCatalogQuery query,
        CancellationToken cancellationToken)
    {
        var text = query.Text?.Trim() ?? string.Empty;
        if (text.Length < MinimumLength)
        {
            return [];
        }

        if (text.Length > MaximumLength)
        {
            text = text[..MaximumLength];
        }

        // Un catalogue peut renvoyer deux fois le même ISBN (deux fiches pour une même édition) : on n'en garde qu'une.
        var found = (await catalog.SearchAsync(text, cancellationToken))
            .DistinctBy(book => book.Isbn)
            .ToList();

        var existingIds = await books.GetIdsByIsbnAsync([.. found.Select(book => book.Isbn)], cancellationToken);

        return
        [
            .. found.Select(book => new CatalogSearchResult(
                book,
                existingIds.TryGetValue(book.Isbn, out var bookId) ? bookId : null)),
        ];
    }
}
