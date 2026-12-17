using SharedBook.Application.Books;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Books;

public sealed class SearchCatalogHandlerTests
{
    private readonly FakeBookCatalog _catalog = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly SearchCatalogHandler _handler;

    public SearchCatalogHandlerTests() => _handler = new SearchCatalogHandler(_catalog, _books, _readings);

    [Fact]
    public async Task Handle_GivesTheRatingsOfBooksAlreadyInSharedBook()
    {
        var catalogBook = _catalog.Add("978-2-07-036002-4", "L'Étranger", "Albert Camus");
        var existing = _books.Add(Book.Create("L'Étranger", ["Albert Camus"], catalogBook.Isbn));
        foreach (var stars in new[] { 5, 4, 4 })
        {
            var reading = Reading.AlreadyRead(UserId.New(), existing.Id, Now);
            reading.Rate(Rating.Of(stars));
            _readings.Add(reading);
        }

        var result = Assert.Single(await SearchAsync("étranger"));

        Assert.Equal(new RatingSummary(3, 4.3), result.Ratings);
    }

    [Fact]
    public async Task Handle_ReturnsWhatTheCatalogFinds()
    {
        _catalog.Add("978-2-07-036002-4", "L'Étranger", "Albert Camus");
        _catalog.Add("978-0-306-40615-7", "La Peste", "Albert Camus");

        var results = await SearchAsync("étranger");

        var result = Assert.Single(results);
        Assert.Equal("L'Étranger", result.Book.Title);
        Assert.Null(result.ExistingBookId);
    }

    [Fact]
    public async Task Handle_FlagsBooksAlreadyInSharedBook()
    {
        // Quelqu'un a déjà ajouté ce livre : l'app le saura, et ses lecteurs se retrouveront sur le même livre.
        var catalogBook = _catalog.Add("978-2-07-036002-4", "L'Étranger", "Albert Camus");
        var existing = _books.Add(Book.Create("L'Étranger", ["Albert Camus"], catalogBook.Isbn));

        var result = Assert.Single(await SearchAsync("étranger"));

        Assert.Equal(existing.Id, result.ExistingBookId);
    }

    [Fact]
    public async Task Handle_RemovesDuplicateIsbns()
    {
        _catalog.Add("978-2-07-036002-4", "L'Étranger", "Albert Camus");
        _catalog.Add("2-07-036002-4", "L'Étranger (autre fiche)", "Albert Camus"); // le même ISBN, en version 10 chiffres

        Assert.Single(await SearchAsync("étranger"));
    }

    [Fact]
    public async Task Handle_ShowsEachWorkOnce()
    {
        // Deux éditions de la même œuvre : une seule ligne dans les résultats, la première trouvée.
        _catalog.AddEditionOf("OL1230613W", "978-2-07-036002-4", "L'Étranger", "Albert Camus");
        _catalog.AddEditionOf("OL1230613W", "978-2-07-030602-2", "L'étranger (édition scolaire)", "Albert Camus");

        var result = Assert.Single(await SearchAsync("étranger"));

        Assert.Equal(Isbn.Parse("978-2-07-036002-4"), result.Book.Isbn);
    }

    [Fact]
    public async Task Handle_FlagsTheWork_EvenInAnotherEdition()
    {
        // Léa a ajouté l'édition Folio ; la recherche trouve l'édition scolaire : c'est le même livre.
        var existing = _books.Add(Book.Create("L'Étranger", ["Albert Camus"], Isbn.Parse("978-2-07-036002-4"), workKey: WorkKey.Parse("OL1230613W")));
        _catalog.AddEditionOf("OL1230613W", "978-2-07-030602-2", "L'étranger (édition scolaire)", "Albert Camus");

        var result = Assert.Single(await SearchAsync("étranger"));

        Assert.Equal(existing.Id, result.ExistingBookId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("L")]
    public async Task Handle_TooShortText_DoesNotBotherTheCatalog(string text)
    {
        Assert.Empty(await SearchAsync(text));

        Assert.Equal(0, _catalog.SearchCount);
    }

    private Task<IReadOnlyList<CatalogSearchResult>> SearchAsync(string text) =>
        _handler.HandleAsync(new SearchCatalogQuery(text), Cancellation);
}
