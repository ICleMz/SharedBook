using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

public sealed class StartReadingHandlerTests
{
    private readonly InMemoryBookRepository _books = new();
    private readonly InMemoryReadingRepository _readings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly StartReadingHandler _handler;

    // xUnit crée une nouvelle instance de la classe pour chaque test :
    // chaque test part donc de fakes vides, sans dépendre de ce qu'ont fait les autres.
    public StartReadingHandlerTests() =>
        _handler = new StartReadingHandler(_books, _readings, _unitOfWork, new FixedTimeProvider(Now));

    [Fact]
    public async Task Handle_StartsTheReadingAtChapterOne()
    {
        // Arrange : un livre existe.
        var book = _books.Add(Book.Create("Dune", ["Frank Herbert"]));
        var readerId = UserId.New();

        // Act : le lecteur le commence.
        var readingId = await _handler.HandleAsync(new StartReadingCommand(readerId, book.Id), Cancellation);

        // Assert : la lecture est créée au chapitre 1, datée d'aujourd'hui, et enregistrée.
        var reading = Assert.Single(_readings.Items);
        Assert.Equal(readingId, reading.Id);
        Assert.Equal(readerId, reading.UserId);
        Assert.Equal(book.Id, reading.BookId);
        Assert.Equal(1, reading.CurrentChapter);
        Assert.Equal(Now, reading.StartedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_UnknownBook_ThrowsNotFound()
    {
        var command = new StartReadingCommand(UserId.New(), BookId.New());

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Empty(_readings.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_BookAlreadyStarted_ThrowsConflict()
    {
        var book = _books.Add(Book.Create("Dune", ["Frank Herbert"]));
        var readerId = UserId.New();
        _readings.Add(Reading.Start(readerId, book.Id, Now));

        await Assert.ThrowsAsync<ConflictException>(
            () => _handler.HandleAsync(new StartReadingCommand(readerId, book.Id), Cancellation));

        Assert.Single(_readings.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
