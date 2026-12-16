using System.Net.Http.Json;
using System.Text.Json;
using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Catalog;

/// <summary>
/// Open Library : un catalogue libre et sans clé, tenu par Internet Archive. Moins de résumés, mais toujours disponible.
/// Documentation : https://openlibrary.org/developers/api
/// </summary>
internal sealed class OpenLibrarySource(HttpClient httpClient) : IBookCatalogSource
{
    public const string BaseAddress = "https://openlibrary.org/";

    private const int MaxSearchResults = 20;

    // Open Library écrit ses champs en snake_case (« author_name », « cover_i »).
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public string Name => "Open Library";

    public bool IsEnabled => true;

    public async Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        var uri = $"search.json?q={Uri.EscapeDataString(text)}&limit={MaxSearchResults}"
            + "&fields=title,author_name,isbn,cover_i";

        var response = await httpClient.GetFromJsonAsync<SearchResponse>(uri, JsonOptions, cancellationToken);

        return [.. (response?.Docs ?? []).Select(ToCatalogBook).OfType<CatalogBook>()];
    }

    public async Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken)
    {
        var key = $"ISBN:{isbn.Value}";
        var uri = $"api/books?bibkeys={key}&format=json&jscmd=data";

        // La réponse est un dictionnaire indexé par la clé demandée ; il est vide si l'ISBN est inconnu.
        var response = await httpClient.GetFromJsonAsync<Dictionary<string, Edition>>(uri, JsonOptions, cancellationToken);
        if (response is null || !response.TryGetValue(key, out var edition) || string.IsNullOrWhiteSpace(edition.Title))
        {
            return null;
        }

        var authors = (edition.Authors ?? []).Select(author => author.Name).OfType<string>().ToList();
        return new CatalogBook(isbn, edition.Title.Trim(), authors, Summary: null, ToUri(edition.Cover?.Medium));
    }

    /// <summary>
    /// Un résultat de recherche Open Library est une œuvre, qui regroupe toutes ses éditions (et leurs ISBN).
    /// On retient le premier ISBN valable, en préférant les ISBN-13.
    /// </summary>
    private static CatalogBook? ToCatalogBook(SearchDoc doc)
    {
        var title = doc.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > Book.TitleMaxLength)
        {
            return null;
        }

        var isbn = (doc.Isbn ?? [])
            .OrderBy(candidate => candidate.Length == 13 ? 0 : 1)
            .Select(candidate => Isbn.TryParse(candidate, out var parsed) ? parsed : null)
            .FirstOrDefault(parsed => parsed is not null);

        if (isbn is null)
        {
            return null;
        }

        var cover = doc.CoverI is { } coverId ? ToUri($"https://covers.openlibrary.org/b/id/{coverId}-M.jpg") : null;
        return new CatalogBook(isbn, title, doc.AuthorName ?? [], Summary: null, cover);
    }

    private static Uri? ToUri(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) ? uri : null;

    // Le format des réponses d'Open Library, limité à ce qui nous sert.
    private sealed record SearchResponse(IReadOnlyList<SearchDoc>? Docs);

    private sealed record SearchDoc(string? Title, IReadOnlyList<string>? AuthorName, IReadOnlyList<string>? Isbn, long? CoverI);

    private sealed record Edition(string? Title, IReadOnlyList<EditionAuthor>? Authors, EditionCover? Cover);

    private sealed record EditionAuthor(string? Name);

    private sealed record EditionCover(string? Medium);
}
