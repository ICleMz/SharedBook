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
                  "key": "/works/OL1112210W",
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
        Assert.Equal(WorkKey.Parse("OL1112210W"), book.WorkKey);

        var query = Assert.Single(handler.Requests).Query;
        Assert.Contains("q=le%20petit%20prince", query, StringComparison.Ordinal);
        Assert.Contains("lang=fr", query, StringComparison.Ordinal); // Open Library choisit l'édition en français
    }

    [Fact]
    public async Task Search_ShowsTheEditionChosenForTheReader()
    {
        // Une réponse réelle (abrégée) à « keleana » : l'œuvre porte son titre original et les ISBN de ses 31 éditions,
        // le premier étant celui d'une traduction chinoise. L'édition retenue pour un lecteur français est jointe.
        const string response = """
            {
              "docs": [
                {
                  "key": "/works/OL16607146W",
                  "title": "Throne of Glass",
                  "author_name": ["Sarah J. Maas"],
                  "isbn": ["9789571059723", "9781408832332"],
                  "cover_i": 15251336,
                  "editions": {
                    "numFound": 1,
                    "docs": [
                      { "title": "Keleana. L'Assassineuse", "isbn": ["9782732456034", "2732456039"], "cover_i": 14836711 }
                    ]
                  }
                }
              ]
            }
            """;
        var handler = FakeHttpHandler.Json(response);

        var books = await new OpenLibrarySource(handler.CreateClient(OpenLibrarySource.BaseAddress))
            .SearchAsync("keleana", Cancellation);

        var book = Assert.Single(books);
        Assert.Equal("Keleana. L'Assassineuse", book.Title);
        Assert.Equal(Isbn.Parse("9782732456034"), book.Isbn); // l'ajouter donnera bien ce titre-là
        Assert.Equal("https://covers.openlibrary.org/b/id/14836711-M.jpg", book.CoverUrl?.ToString());
        Assert.Equal(["Sarah J. Maas"], book.Authors);
        Assert.Equal(WorkKey.Parse("OL16607146W"), book.WorkKey);
    }

    [Fact]
    public async Task Search_EditionWithoutIsbn_FallsBackOnTheWork_PreferringAFrenchIsbn()
    {
        // L'édition retenue n'a pas d'ISBN (on ne pourrait pas l'ajouter) : on montre l'œuvre, avec l'un de ses ISBN,
        // de préférence celui d'une édition de langue française plutôt que le premier venu.
        const string response = """
            {
              "docs": [
                {
                  "key": "/works/OL16607146W",
                  "title": "Throne of Glass",
                  "author_name": ["Sarah J. Maas"],
                  "isbn": ["9789571059723", "2732456039", "9781408832332"],
                  "editions": { "docs": [ { "title": "Keleana" } ] }
                }
              ]
            }
            """;

        var books = await new OpenLibrarySource(FakeHttpHandler.Json(response).CreateClient(OpenLibrarySource.BaseAddress))
            .SearchAsync("keleana", Cancellation);

        var book = Assert.Single(books);
        Assert.Equal("Throne of Glass", book.Title);
        Assert.Equal(Isbn.Parse("9782732456034"), book.Isbn); // l'ISBN-10 « 2… » de l'édition française
        Assert.Null(book.CoverUrl);
    }

    // Deux vues réelles (abrégées) de la même édition. Dans « details », Open Library n'a pas toujours le nom des
    // auteurs (il les range parfois sur l'œuvre) : c'est « data » qui les donne.
    private const string LittlePrinceData = """
        {
          "ISBN:9780156012195": {
            "title": "The Little Prince",
            "authors": [{ "url": "https://openlibrary.org/authors/OL31901A", "name": "Antoine de Saint-Exupéry" }],
            "cover": { "small": "https://covers.openlibrary.org/b/id/7268667-S.jpg", "medium": "https://covers.openlibrary.org/b/id/7268667-M.jpg" }
          }
        }
        """;

    private const string LittlePrinceDetails = """
        {
          "ISBN:9780156012195": {
            "bib_key": "ISBN:9780156012195",
            "details": {
              "type": { "key": "/type/edition" },
              "title": "The Little Prince",
              "covers": [7268667],
              "works": [{ "key": "/works/OL10263W" }],
              "key": "/books/OL7826547M"
            }
          }
        }
        """;

    [Fact]
    public async Task FindByIsbn_TranslatesTheEdition_WithItsWork()
    {
        var isbn = Isbn.Parse("9780156012195");
        var handler = FakeHttpHandler.JsonByAddress(("jscmd=data", LittlePrinceData), ("jscmd=details", LittlePrinceDetails));

        var book = await new OpenLibrarySource(handler.CreateClient(OpenLibrarySource.BaseAddress))
            .FindByIsbnAsync(isbn, Cancellation);

        Assert.NotNull(book);
        Assert.Equal("The Little Prince", book.Title);
        Assert.Equal(["Antoine de Saint-Exupéry"], book.Authors);
        Assert.Equal(isbn, book.Isbn);
        Assert.Equal("https://covers.openlibrary.org/b/id/7268667-M.jpg", book.CoverUrl?.ToString());
        Assert.Equal(WorkKey.Parse("OL10263W"), book.WorkKey);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task FindByIsbn_WorkUnavailable_TheEditionIsStillFound()
    {
        // La vue « details » ne répond pas : le livre reste ajoutable, sans son œuvre.
        var handler = FakeHttpHandler.JsonByAddress(("jscmd=data", LittlePrinceData));

        var book = await new OpenLibrarySource(handler.CreateClient(OpenLibrarySource.BaseAddress))
            .FindByIsbnAsync(Isbn.Parse("9780156012195"), Cancellation);

        Assert.Equal("The Little Prince", book?.Title);
        Assert.Null(book?.WorkKey);
    }

    [Fact]
    public async Task FindByIsbn_UnknownIsbn_ReturnsNull()
    {
        // Pour un ISBN inconnu, Open Library répond 200 avec un objet vide.
        var source = new OpenLibrarySource(FakeHttpHandler.Json("{}").CreateClient(OpenLibrarySource.BaseAddress));

        Assert.Null(await source.FindByIsbnAsync(Isbn.Parse("9780306406157"), Cancellation));
    }
}
