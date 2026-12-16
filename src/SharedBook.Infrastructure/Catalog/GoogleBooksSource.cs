using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using SharedBook.Application.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Catalog;

/// <summary>
/// Google Books : la meilleure couverture des livres français, et des résumés.
/// Documentation : https://developers.google.com/books/docs/v1/using
/// </summary>
internal sealed partial class GoogleBooksSource(HttpClient httpClient, IOptions<CatalogOptions> options) : IBookCatalogSource
{
    public const string BaseAddress = "https://www.googleapis.com/books/v1/";

    private const int MaxSearchResults = 20;

    public string Name => "Google Books";

    public bool IsEnabled => !string.IsNullOrWhiteSpace(options.Value.GoogleBooksApiKey);

    public Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken) =>
        QueryAsync(text, MaxSearchResults, cancellationToken);

    public async Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken)
    {
        // « isbn: » est un filtre de Google Books : seule l'édition qui porte cet ISBN est renvoyée.
        var books = await QueryAsync($"isbn:{isbn.Value}", maxResults: 5, cancellationToken);
        return books.FirstOrDefault(book => book.Isbn == isbn);
    }

    private async Task<IReadOnlyList<CatalogBook>> QueryAsync(string query, int maxResults, CancellationToken cancellationToken)
    {
        var uri = $"volumes?q={Uri.EscapeDataString(query)}&maxResults={maxResults}&printType=books"
            + $"&key={Uri.EscapeDataString(options.Value.GoogleBooksApiKey ?? string.Empty)}";

        var response = await httpClient.GetFromJsonAsync<VolumesResponse>(uri, cancellationToken);

        // Sans résultat, Google Books ne renvoie pas de liste vide : il omet simplement « items ».
        return [.. (response?.Items ?? []).Select(volume => ToCatalogBook(volume.VolumeInfo)).OfType<CatalogBook>()];
    }

    /// <summary>Traduit une fiche Google Books. Une fiche sans titre ou sans ISBN est ignorée : on ne pourrait pas l'ajouter.</summary>
    private static CatalogBook? ToCatalogBook(VolumeInfo? info)
    {
        var title = info?.Title?.Trim();
        if (info is null || string.IsNullOrEmpty(title) || title.Length > Book.TitleMaxLength)
        {
            return null;
        }

        // L'ISBN-13 d'abord ; l'ISBN-10 sinon (il est converti en ISBN-13 par le Domain).
        var isbn = (info.IndustryIdentifiers ?? [])
            .OrderBy(identifier => identifier.Type == "ISBN_13" ? 0 : 1)
            .Where(identifier => identifier.Type is "ISBN_13" or "ISBN_10")
            .Select(identifier => Isbn.TryParse(identifier.Identifier, out var parsed) ? parsed : null)
            .FirstOrDefault(parsed => parsed is not null);

        return isbn is null
            ? null
            : new CatalogBook(isbn, title, info.Authors ?? [], ToPlainText(info.Description), ToCoverUrl(info.ImageLinks));
    }

    /// <summary>Les résumés de Google Books contiennent parfois du HTML (« &lt;p&gt; », « &lt;b&gt; »…) : on garde le texte.</summary>
    private static string? ToPlainText(string? html)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            return null;
        }

        var withLineBreaks = LineBreakTags().Replace(html, "\n");
        var text = WebUtility.HtmlDecode(HtmlTags().Replace(withLineBreaks, string.Empty));
        return BlankLines().Replace(text, "\n\n").Trim();
    }

    /// <summary>Google donne des adresses en http, et ajoute par défaut un effet de page cornée : on passe en https, sans l'effet.</summary>
    private static Uri? ToCoverUrl(ImageLinks? links)
    {
        var address = links?.Thumbnail ?? links?.SmallThumbnail;
        if (address is null)
        {
            return null;
        }

        address = address.Replace("http://", "https://", StringComparison.Ordinal)
            .Replace("&edge=curl", string.Empty, StringComparison.Ordinal);
        return Uri.TryCreate(address, UriKind.Absolute, out var uri) ? uri : null;
    }

    [GeneratedRegex(@"<\s*(br|/p|/div)\s*/?\s*>", RegexOptions.IgnoreCase)]
    private static partial Regex LineBreakTags();

    [GeneratedRegex("<[^>]+>")]
    private static partial Regex HtmlTags();

    [GeneratedRegex(@"\n\s*\n+")]
    private static partial Regex BlankLines();

    // Le format des réponses de Google Books, limité à ce qui nous sert.
    private sealed record VolumesResponse(IReadOnlyList<Volume>? Items);

    private sealed record Volume(VolumeInfo? VolumeInfo);

    private sealed record VolumeInfo(
        string? Title,
        IReadOnlyList<string>? Authors,
        string? Description,
        IReadOnlyList<IndustryIdentifier>? IndustryIdentifiers,
        ImageLinks? ImageLinks);

    private sealed record IndustryIdentifier(string? Type, string? Identifier);

    private sealed record ImageLinks(string? Thumbnail, string? SmallThumbnail);
}
