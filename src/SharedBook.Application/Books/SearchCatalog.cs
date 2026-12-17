using SharedBook.Application.Readings;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;

namespace SharedBook.Application.Books;

/// <summary>Un lecteur cherche un livre par son titre, son auteur…</summary>
public sealed record SearchCatalogQuery(string Text);

/// <summary>
/// Un résultat de recherche. S'il est déjà dans SharedBook, on donne son identifiant (pas besoin de l'ajouter)
/// et le résumé de ses notes.
/// </summary>
public sealed record CatalogSearchResult(CatalogBook Book, BookId? ExistingBookId, RatingSummary Ratings);

public sealed class SearchCatalogHandler(IBookCatalog catalog, IBookRepository books, IReadingRepository readings)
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

        // Un catalogue peut renvoyer deux fois le même ISBN (deux fiches pour une même édition),
        // ou plusieurs éditions d'une même œuvre : on ne garde que la première de chaque.
        var seenWorks = new HashSet<WorkKey>();
        var found = (await catalog.SearchAsync(text, cancellationToken))
            .DistinctBy(book => book.Isbn)
            .Where(book => book.WorkKey is null || seenWorks.Add(book.WorkKey))
            .ToList();

        // Déjà dans SharedBook : la même œuvre (dans n'importe quelle édition), ou à défaut la même édition.
        var idsByWork = await books.GetIdsByWorkKeyAsync([.. found.Select(book => book.WorkKey).OfType<WorkKey>()], cancellationToken);
        var idsByIsbn = await books.GetIdsByIsbnAsync([.. found.Select(book => book.Isbn)], cancellationToken);

        BookId? ExistingId(CatalogBook book) =>
            book.WorkKey is not null && idsByWork.TryGetValue(book.WorkKey, out var byWork) ? byWork
            : idsByIsbn.TryGetValue(book.Isbn, out var byIsbn) ? byIsbn
            : null;

        var existingIds = found.Select(ExistingId).ToList();

        // Les notes de ceux qui sont déjà là, en une seule requête.
        var ratings = await readings.GetRatingSummariesAsync([.. existingIds.OfType<BookId>().Distinct()], cancellationToken);

        return
        [
            .. found.Select((book, index) => new CatalogSearchResult(
                book,
                existingIds[index],
                existingIds[index] is { } bookId ? ratings.GetValueOrDefault(bookId, RatingSummary.None) : RatingSummary.None)),
        ];
    }
}
