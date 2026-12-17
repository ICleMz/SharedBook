using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Books;

public sealed class AddBookHandlerTests
{
    private readonly FakeBookCatalog _catalog = new();
    private readonly InMemoryBookRepository _books = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly AddBookHandler _handler;

    public AddBookHandlerTests() => _handler = new AddBookHandler(_catalog, _books, _unitOfWork);

    [Fact]
    public async Task Handle_NewIsbn_CreatesTheBookFromTheCatalog()
    {
        var catalogBook = _catalog.Add("978-2-07-036002-4", "L'Étranger", "Albert Camus");

        var added = await AddAsync("9782070360024");

        Assert.True(added.IsNew);
        var book = Assert.Single(_books.Items);
        Assert.Equal(book.Id, added.Book.Id);
        Assert.Equal("L'Étranger", book.Title);
        Assert.Equal(["Albert Camus"], book.Authors);
        Assert.Equal([new Edition(catalogBook.Isbn)], book.Editions);
        Assert.Equal(catalogBook.Summary, book.Summary);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_NewWork_RemembersItsWork()
    {
        _catalog.AddEditionOf("OL1230613W", "978-2-07-036002-4", "L'Étranger", "Albert Camus");

        await AddAsync("9782070360024");

        Assert.Equal(WorkKey.Parse("OL1230613W"), Assert.Single(_books.Items).WorkKey);
    }

    [Fact]
    public async Task Handle_AnotherEditionOfAKnownWork_JoinsTheSameBook()
    {
        // Léa a ajouté L'Étranger en Folio ; Manon ajoute l'édition scolaire. C'est le même livre : mêmes réactions.
        var folio = Book.Create("L'Étranger", ["Albert Camus"], Isbn.Parse("978-2-07-036002-4"), workKey: WorkKey.Parse("OL1230613W"));
        _books.Add(folio);
        _catalog.AddEditionOf("OL1230613W", "978-2-07-030602-2", "L'étranger (édition scolaire)", "Albert Camus");

        var added = await AddAsync("9782070306022");

        Assert.False(added.IsNew);
        Assert.Equal(folio.Id, added.Book.Id);
        Assert.Single(_books.Items);
        Assert.Equal(2, folio.Editions.Count);
        Assert.Equal("L'Étranger", added.Book.Title); // le titre reste celui du livre déjà là
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_KnownIsbn_ReturnsTheExistingBook_WithoutAskingTheCatalog()
    {
        var existing = _books.Add(Book.Create("L'Étranger", ["Albert Camus"], Isbn.Parse("978-2-07-036002-4")));

        var added = await AddAsync("2-07-036002-4"); // le même livre, saisi en ISBN-10

        Assert.False(added.IsNew);
        Assert.Equal(existing.Id, added.Book.Id);
        Assert.Equal(0, _catalog.LookupCount);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_IsbnUnknownToTheCatalogs_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => AddAsync("978-0-306-40615-7"));

        Assert.Empty(_books.Items);
    }

    private Task<AddedBook> AddAsync(string isbn) =>
        _handler.HandleAsync(new AddBookCommand(Isbn.Parse(isbn)), Cancellation);
}
