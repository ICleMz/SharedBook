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
            + "&fields=key,title,author_name,isbn,cover_i";

        var response = await httpClient.GetFromJsonAsync<SearchResponse>(uri, JsonOptions, cancellationToken);

        return [.. (response?.Docs ?? []).Select(ToCatalogBook).OfType<CatalogBook>()];
    }

    /// <summary>
    /// Deux vues de la même édition, demandées en parallèle : « data » donne le titre, les auteurs (avec leur nom, même
    /// quand Open Library les range sur l'œuvre) et la couverture ; « details » donne l'œuvre à laquelle l'édition appartient.
    /// </summary>
    public async Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken)
    {
        var key = $"ISBN:{isbn.Value}";

        // Les réponses sont des dictionnaires indexés par la clé demandée ; ils sont vides si l'ISBN est inconnu.
        var editionRequest = httpClient.GetFromJsonAsync<Dictionary<string, Edition>>(
            $"api/books?bibkeys={key}&format=json&jscmd=data", JsonOptions, cancellationToken);
        var workRequest = FindWorkKeyAsync(key, cancellationToken);
        await Task.WhenAll(editionRequest, workRequest);

        var response = await editionRequest;
        if (response is null || !response.TryGetValue(key, out var edition) || string.IsNullOrWhiteSpace(edition.Title))
        {
            return null;
        }

        var authors = (edition.Authors ?? []).Select(author => author.Name).OfType<string>().ToList();
        return new CatalogBook(isbn, edition.Title.Trim(), authors, Summary: null, ToUri(edition.Cover?.Medium), await workRequest);
    }

    /// <summary>
    /// L'œuvre est un plus : si Open Library ne la donne pas, le livre reste ajoutable, simplement sans être regroupé
    /// avec ses autres éditions. Seule l'annulation demandée par l'appelant interrompt tout.
    /// </summary>
    private async Task<WorkKey?> FindWorkKeyAsync(string bibKey, CancellationToken cancellationToken)
    {
        try
        {
            var response = await httpClient.GetFromJsonAsync<Dictionary<string, BookEntry>>(
                $"api/books?bibkeys={bibKey}&format=json&jscmd=details", JsonOptions, cancellationToken);

            return response?.GetValueOrDefault(bibKey)?.Details?.Works?
                .Select(work => ToWorkKey(work.Key))
                .FirstOrDefault(parsed => parsed is not null);
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TaskCanceledException
            && !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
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

        var cover = doc.CoverI is { } coverId ? CoverAddress(coverId) : null;
        return new CatalogBook(isbn, title, doc.AuthorName ?? [], Summary: null, cover, ToWorkKey(doc.Key));
    }

    private static Uri? CoverAddress(long coverId) => ToUri($"https://covers.openlibrary.org/b/id/{coverId}-M.jpg");

    private static Uri? ToUri(string? address) =>
        Uri.TryCreate(address, UriKind.Absolute, out var uri) ? uri : null;

    /// <summary>Open Library désigne une œuvre par un chemin, « /works/OL93842W » : on n'en garde que l'identifiant.</summary>
    private static WorkKey? ToWorkKey(string? path) =>
        path?.StartsWith("/works/", StringComparison.Ordinal) == true && WorkKey.TryParse(path["/works/".Length..], out var key)
            ? key
            : null;

    // Le format des réponses d'Open Library, limité à ce qui nous sert.
    private sealed record SearchResponse(IReadOnlyList<SearchDoc>? Docs);

    private sealed record SearchDoc(
        string? Key,
        string? Title,
        IReadOnlyList<string>? AuthorName,
        IReadOnlyList<string>? Isbn,
        long? CoverI);

    private sealed record Edition(string? Title, IReadOnlyList<EditionAuthor>? Authors, EditionCover? Cover);

    private sealed record EditionAuthor(string? Name);

    private sealed record EditionCover(string? Medium);

    private sealed record BookEntry(EditionDetails? Details);

    private sealed record EditionDetails(IReadOnlyList<WorkReference>? Works);

    private sealed record WorkReference(string? Key);
}
