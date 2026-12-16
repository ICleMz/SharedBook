using System.Net;
using Microsoft.Extensions.Options;
using SharedBook.Domain.Books;
using SharedBook.Infrastructure.Catalog;

namespace SharedBook.Api.IntegrationTests.Catalog;

/// <summary>La traduction des réponses de Google Books, sur une réponse type enregistrée ici (sans réseau).</summary>
public sealed class GoogleBooksSourceTests
{
    // Le format réel de l'API : une fiche complète, une fiche sans ISBN, une fiche avec un ISBN-10 seulement.
    private const string SearchResponse = """
        {
          "kind": "books#volumes",
          "totalItems": 3,
          "items": [
            {
              "id": "abc",
              "volumeInfo": {
                "title": "L'Étranger",
                "authors": ["Albert Camus"],
                "description": "<p>Quand la sonnerie a retenti, <b>Meursault</b>…</p><p>L&#39;absurde selon Camus.</p>",
                "industryIdentifiers": [
                  { "type": "ISBN_10", "identifier": "2070360024" },
                  { "type": "ISBN_13", "identifier": "9782070360024" }
                ],
                "imageLinks": {
                  "smallThumbnail": "http://books.google.com/books/content?id=abc&printsec=frontcover&img=1&zoom=5&edge=curl&source=gbs_api",
                  "thumbnail": "http://books.google.com/books/content?id=abc&printsec=frontcover&img=1&zoom=1&edge=curl&source=gbs_api"
                }
              }
            },
            {
              "id": "sans-isbn",
              "volumeInfo": {
                "title": "Une fiche sans ISBN",
                "industryIdentifiers": [{ "type": "OTHER", "identifier": "UOM:39015012345678" }]
              }
            },
            {
              "id": "def",
              "volumeInfo": {
                "title": "La Peste",
                "authors": ["Albert Camus"],
                "industryIdentifiers": [{ "type": "ISBN_10", "identifier": "0306406152" }]
              }
            }
          ]
        }
        """;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_TranslatesTheBooksThatHaveAnIsbn()
    {
        var books = await CreateSource(FakeHttpHandler.Json(SearchResponse)).SearchAsync("camus", Cancellation);

        Assert.Equal(2, books.Count);

        var stranger = books[0];
        Assert.Equal("L'Étranger", stranger.Title);
        Assert.Equal(["Albert Camus"], stranger.Authors);
        Assert.Equal(Isbn.Parse("9782070360024"), stranger.Isbn);
        Assert.Equal("Quand la sonnerie a retenti, Meursault…\nL'absurde selon Camus.", stranger.Summary);
        Assert.Equal(
            "https://books.google.com/books/content?id=abc&printsec=frontcover&img=1&zoom=1&source=gbs_api",
            stranger.CoverUrl?.ToString());

        // Un ISBN-10 seul suffit : il devient un ISBN-13.
        Assert.Equal(Isbn.Parse("9780306406157"), books[1].Isbn);
        Assert.Null(books[1].Summary);
    }

    [Fact]
    public async Task Search_SendsTheTextAndTheApiKey()
    {
        var handler = FakeHttpHandler.Json(SearchResponse);

        await CreateSource(handler).SearchAsync("l'étranger camus", Cancellation);

        var query = Assert.Single(handler.Requests).Query;
        Assert.Contains("q=l%27%C3%A9tranger%20camus", query, StringComparison.Ordinal);
        Assert.Contains("key=test-key", query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Search_NoResult_ReturnsAnEmptyList()
    {
        // Sans résultat, Google Books omet tout simplement la liste « items ».
        var source = CreateSource(FakeHttpHandler.Json("""{ "kind": "books#volumes", "totalItems": 0 }"""));

        Assert.Empty(await source.SearchAsync("zzzz", Cancellation));
    }

    [Fact]
    public async Task FindByIsbn_AsksForThatIsbnOnly()
    {
        var handler = FakeHttpHandler.Json(SearchResponse);

        var book = await CreateSource(handler).FindByIsbnAsync(Isbn.Parse("9780306406157"), Cancellation);

        Assert.Equal("La Peste", book?.Title);
        Assert.Contains("q=isbn%3A9780306406157", Assert.Single(handler.Requests).Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task QuotaExceeded_IsReportedAsAnError()
    {
        // Le catalogue de secours prendra le relais : c'est le rôle de FallbackBookCatalog.
        var source = CreateSource(new FakeHttpHandler(HttpStatusCode.TooManyRequests, "{}"));

        await Assert.ThrowsAsync<HttpRequestException>(() => source.SearchAsync("camus", Cancellation));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void WithoutApiKey_IsDisabled(string? apiKey) =>
        Assert.False(CreateSource(FakeHttpHandler.Json("{}"), apiKey).IsEnabled);

    private static GoogleBooksSource CreateSource(FakeHttpHandler handler, string? apiKey = "test-key") =>
        new(handler.CreateClient(GoogleBooksSource.BaseAddress), Options.Create(new CatalogOptions { GoogleBooksApiKey = apiKey }));
}
