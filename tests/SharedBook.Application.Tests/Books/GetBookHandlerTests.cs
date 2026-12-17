using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Books;

public sealed class GetBookHandlerTests
{
    private readonly InMemoryBookRepository _books = new();
    private readonly GetBookHandler _handler;

    public GetBookHandlerTests() => _handler = new GetBookHandler(_books);

    [Fact]
    public async Task Handle_ReturnsTheBook()
    {
        var book = _books.Add(Book.Create("L'Étranger", ["Albert Camus"], Isbn.Parse("978-2-07-036002-4")));

        var details = await _handler.HandleAsync(new GetBookQuery(book.Id), Cancellation);

        Assert.Equal("L'Étranger", details.Title);
        Assert.Equal([Isbn.Parse("978-2-07-036002-4")], details.Isbns);
    }

    [Fact]
    public async Task Handle_UnknownBook_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new GetBookQuery(BookId.New()), Cancellation));
}
