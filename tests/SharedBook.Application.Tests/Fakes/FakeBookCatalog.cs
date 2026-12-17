using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Application.Tests.Fakes;

/// <summary>Un faux catalogue : il connaît les livres qu'on lui a donnés, et compte les fois où on l'interroge.</summary>
internal sealed class FakeBookCatalog : IBookCatalog
{
    public List<CatalogBook> Books { get; } = [];

    public int SearchCount { get; private set; }

    public int LookupCount { get; private set; }

    public CatalogBook Add(string isbn, string title, params string[] authors)
    {
        var book = new CatalogBook(Isbn.Parse(isbn), title, authors, Summary: $"Résumé de {title}", CoverUrl: null);
        Books.Add(book);
        return book;
    }

    /// <summary>Une édition dont le catalogue connaît l'œuvre.</summary>
    public CatalogBook AddEditionOf(string workKey, string isbn, string title, params string[] authors)
    {
        var book = new CatalogBook(Isbn.Parse(isbn), title, authors, Summary: $"Résumé de {title}", CoverUrl: null, WorkKey.Parse(workKey));
        Books.Add(book);
        return book;
    }

    /// <summary>Renvoie tous les livres dont le titre contient le texte cherché.</summary>
    public Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        SearchCount++;
        return Task.FromResult<IReadOnlyList<CatalogBook>>(
            [.. Books.Where(book => book.Title.Contains(text, StringComparison.OrdinalIgnoreCase))]);
    }

    public Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken)
    {
        LookupCount++;
        return Task.FromResult(Books.FirstOrDefault(book => book.Isbn == isbn));
    }
}
