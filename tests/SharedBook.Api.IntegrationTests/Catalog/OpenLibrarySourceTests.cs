using SharedBook.Domain.Books;
using SharedBook.Infrastructure.Catalog;

namespace SharedBook.Api.IntegrationTests.Catalog;

/// <summary>La traduction des réponses d'Open Library, sur des réponses types enregistrées ici (sans réseau).</summary>
public sealed class OpenLibrarySourceTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_TranslatesTheWorksThatHaveAnIsbn()
    {
        // Un résultat Open Library est une œuvre, avec les ISBN de toutes ses éditions.
        const string response = """
            {
              "numFound": 2,
              "docs": [
                {
                  "title": "Le petit prince",
                  "author_name": ["Antoine de Saint-Exupéry"],
                  "isbn": ["3933575036", "9781547205257", "pas-un-isbn"],
                  "cover_i": 10708272
                },
                { "title": "Une œuvre sans ISBN", "author_name": ["Anonyme"] }
              ]
            }
            """;
        var handler = FakeHttpHandler.Json(response);

        var books = await new OpenLibrarySource(handler.CreateClient(OpenLibrarySource.BaseAddress))
            .SearchAsync("le petit prince", Cancellation);

        var book = Assert.Single(books);
        Assert.Equal("Le petit prince", book.Title);
        Assert.Equal(["Antoine de Saint-Exupéry"], book.Authors);
        Assert.Equal(Isbn.Parse("9781547205257"), book.Isbn); // l'ISBN-13 est préféré
        Assert.Equal("https://covers.openlibrary.org/b/id/10708272-M.jpg", book.CoverUrl?.ToString());
        Assert.Contains("q=le%20petit%20prince", Assert.Single(handler.Requests).Query, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FindByIsbn_TranslatesTheEdition()
    {
        const string response = """
            {
              "ISBN:9780156012195": {
                "title": "The Little Prince",
                "authors": [{ "url": "https://openlibrary.org/authors/OL31901A", "name": "Antoine de Saint-Exupéry" }],
                "cover": { "small": "https://covers.openlibrary.org/b/id/7268667-S.jpg", "medium": "https://covers.openlibrary.org/b/id/7268667-M.jpg" }
              }
            }
            """;
        var isbn = Isbn.Parse("9780156012195");

        var book = await new OpenLibrarySource(FakeHttpHandler.Json(response).CreateClient(OpenLibrarySource.BaseAddress))
            .FindByIsbnAsync(isbn, Cancellation);

        Assert.NotNull(book);
        Assert.Equal("The Little Prince", book.Title);
        Assert.Equal(["Antoine de Saint-Exupéry"], book.Authors);
        Assert.Equal(isbn, book.Isbn);
        Assert.Equal("https://covers.openlibrary.org/b/id/7268667-M.jpg", book.CoverUrl?.ToString());
    }

    [Fact]
    public async Task FindByIsbn_UnknownIsbn_ReturnsNull()
    {
        // Pour un ISBN inconnu, Open Library répond 200 avec un objet vide.
        var source = new OpenLibrarySource(FakeHttpHandler.Json("{}").CreateClient(OpenLibrarySource.BaseAddress));

        Assert.Null(await source.FindByIsbnAsync(Isbn.Parse("9780306406157"), Cancellation));
    }
}
