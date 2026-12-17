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

    /// <summary>
    /// L'app est en français : pour chaque œuvre trouvée, Open Library choisit l'édition qui répond le mieux à la
    /// recherche, en préférant cette langue. Sans elle, on ne voyait que le titre de l'œuvre (souvent l'original
    /// anglais) et le premier ISBN venu, parfois celui d'une traduction chinoise.
    /// </summary>
    private const string ReaderLanguage = "fr";

    // Open Library écrit ses champs en snake_case (« author_name », « cover_i »).
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
    };

    public string Name => "Open Library";

    public bool IsEnabled => true;

    public async Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken)
    {
        var uri = $"search.json?q={Uri.EscapeDataString(text)}&lang={ReaderLanguage}&limit={MaxSearchResults}"
            + "&fields=key,title,author_name,isbn,cover_i,editions,editions.title,editions.isbn,editions.cover_i";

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
    /// Un résultat de recherche Open Library est une œuvre, qui regroupe toutes ses éditions (et leurs ISBN). On montre
    /// l'édition qu'Open Library a choisie pour le lecteur : son titre, son ISBN et sa couverture vont ensemble, et
    /// l'ajouter donnera bien ce titre-là. Si elle n'a pas d'ISBN, on se rabat sur l'œuvre et l'un de ses ISBN.
    /// </summary>
    private static CatalogBook? ToCatalogBook(SearchDoc doc)
    {
        var authors = doc.AuthorName ?? [];
        var workKey = ToWorkKey(doc.Key);

        if (doc.Editions?.Docs?.FirstOrDefault() is { } edition
            && UsableTitle(edition.Title) is { } editionTitle
            && PreferredIsbn(edition.Isbn) is { } editionIsbn)
        {
            return new CatalogBook(editionIsbn, editionTitle, authors, Summary: null, CoverAddress(edition.CoverI ?? doc.CoverI), workKey);
        }

        return UsableTitle(doc.Title) is { } title && PreferredIsbn(doc.Isbn) is { } isbn
            ? new CatalogBook(isbn, title, authors, Summary: null, CoverAddress(doc.CoverI), workKey)
            : null;
    }

    private static string? UsableTitle(string? title) =>
        title?.Trim() is { Length: > 0 and <= Book.TitleMaxLength } trimmed ? trimmed : null;

    /// <summary>
    /// Le premier ISBN valable, en préférant ceux des éditions de langue française (le groupe d'enregistrement 2,
    /// ou 979-10 pour la France) : parmi les ISBN de toute une œuvre, le premier venu peut être celui d'une traduction.
    /// Puis les ISBN-13, ceux des éditions récentes.
    /// </summary>
    private static Isbn? PreferredIsbn(IReadOnlyList<string>? candidates) =>
        (candidates ?? [])
            .Select(candidate => (Written: candidate, Parsed: Isbn.TryParse(candidate, out var parsed) ? parsed : null))
            .Where(candidate => candidate.Parsed is not null)
            .OrderBy(candidate => IsFrenchLanguage(candidate.Parsed!) ? 0 : 1)
            .ThenBy(candidate => candidate.Written.Length == 13 ? 0 : 1)
            .Select(candidate => candidate.Parsed)
            .FirstOrDefault();

    private static bool IsFrenchLanguage(Isbn isbn) =>
        isbn.Value.StartsWith("9782", StringComparison.Ordinal) || isbn.Value.StartsWith("97910", StringComparison.Ordinal);

    private static Uri? CoverAddress(long? coverId) =>
        coverId is { } id ? ToUri($"https://covers.openlibrary.org/b/id/{id}-M.jpg") : null;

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
        long? CoverI,
        SearchEditions? Editions);

    /// <summary>Avec « lang », Open Library joint à chaque œuvre l'édition qu'il retient, seule dans « docs ».</summary>
    private sealed record SearchEditions(IReadOnlyList<SearchEdition>? Docs);

    private sealed record SearchEdition(string? Title, IReadOnlyList<string>? Isbn, long? CoverI);

    private sealed record Edition(string? Title, IReadOnlyList<EditionAuthor>? Authors, EditionCover? Cover);

    private sealed record EditionAuthor(string? Name);

    private sealed record EditionCover(string? Medium);

    private sealed record BookEntry(EditionDetails? Details);

    private sealed record EditionDetails(IReadOnlyList<WorkReference>? Works);

    private sealed record WorkReference(string? Key);
}
