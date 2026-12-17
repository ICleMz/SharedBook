using Microsoft.Extensions.Options;
using SharedBook.Domain.Books;
using SharedBook.Infrastructure.Catalog;

namespace SharedBook.Api.IntegrationTests.Catalog;

/// <summary>
/// Des tests « de contrat » : ils interrogent les vrais services, sur Internet, pour vérifier que nos adaptateurs
/// comprennent toujours leurs réponses. Ils dépendent du réseau et des quotas : ils ne tournent ni avec les autres
/// tests, ni dans la CI, seulement à la demande :
/// <c>dotnet test --project tests/SharedBook.Api.IntegrationTests -- --explicit only</c>
/// </summary>
public sealed class CatalogContractTests
{
    /// <summary>« Le Petit Prince » (Harcourt), un ISBN connu d'Open Library.</summary>
    private static readonly Isbn LittlePrince = Isbn.Parse("9780156012195");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact(Explicit = true)]
    public async Task OpenLibrary_Search()
    {
        var books = await OpenLibrary().SearchAsync("le petit prince saint-exupéry", Cancellation);

        Assert.NotEmpty(books);
        Assert.All(books, book => Assert.False(string.IsNullOrWhiteSpace(book.Title)));
        Assert.All(books, book => Assert.NotNull(book.WorkKey)); // chaque résultat Open Library est une œuvre
    }

    [Fact(Explicit = true)]
    public async Task OpenLibrary_Search_PrefersTheFrenchEdition()
    {
        // L'œuvre s'appelle « Throne of Glass » chez Open Library ; sa traduction française, « Keleana ».
        var books = await OpenLibrary().SearchAsync("keleana assassineuse", Cancellation);

        var book = Assert.Single(books, book => book.Authors.Contains("Sarah J. Maas"));
        Assert.Contains("Keleana", book.Title, StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith("9782", book.Isbn.Value, StringComparison.Ordinal);
    }

    [Fact(Explicit = true)]
    public async Task OpenLibrary_FindByIsbn()
    {
        var book = await OpenLibrary().FindByIsbnAsync(LittlePrince, Cancellation);

        Assert.NotNull(book);
        Assert.Contains("Prince", book.Title, StringComparison.OrdinalIgnoreCase);
        Assert.NotEmpty(book.Authors);
        Assert.NotNull(book.WorkKey); // l'œuvre de l'édition, qui regroupe ses lecteurs
    }

    [Fact(Explicit = true)]
    public async Task GoogleBooks_SearchAndFindByIsbn()
    {
        var apiKey = Environment.GetEnvironmentVariable("SHAREDBOOK_GOOGLE_BOOKS_API_KEY");
        Assert.SkipWhen(
            string.IsNullOrWhiteSpace(apiKey),
            "Sans clé d'API (variable SHAREDBOOK_GOOGLE_BOOKS_API_KEY), Google Books n'est pas interrogé.");

        using var client = new HttpClient { BaseAddress = new Uri(GoogleBooksSource.BaseAddress) };
        var google = new GoogleBooksSource(client, Options.Create(new CatalogOptions { GoogleBooksApiKey = apiKey }));

        Assert.NotEmpty(await google.SearchAsync("le petit prince saint-exupéry", Cancellation));
        Assert.NotNull(await google.FindByIsbnAsync(LittlePrince, Cancellation));
    }

    private static OpenLibrarySource OpenLibrary()
    {
        var client = new HttpClient { BaseAddress = new Uri(OpenLibrarySource.BaseAddress) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("SharedBook/1.0");
        return new OpenLibrarySource(client);
    }
}
