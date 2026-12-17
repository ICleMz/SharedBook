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
    private readonly InMemoryUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly StartReadingHandler _handler;

    // xUnit crée une nouvelle instance de la classe pour chaque test :
    // chaque test part donc de fakes vides, sans dépendre de ce qu'ont fait les autres.
    public StartReadingHandlerTests() =>
        _handler = new StartReadingHandler(_books, _readings, _users, _unitOfWork, new FixedTimeProvider(Now));

    [Fact]
    public async Task Handle_StartsTheReadingAtChapterOne()
    {
        // Arrange : un livre et un lecteur existent.
        var book = _books.Add(Book.Create("Dune", ["Frank Herbert"]));
        var reader = _users.Add(User.Create("Léa"));

        // Act : le lecteur commence le livre.
        var readingId = await _handler.HandleAsync(new StartReadingCommand(reader.Id, book.Id), Cancellation);

        // Assert : la lecture est créée au chapitre 1, datée d'aujourd'hui, et enregistrée.
        var reading = Assert.Single(_readings.Items);
        Assert.Equal(readingId, reading.Id);
        Assert.Equal(reader.Id, reading.UserId);
        Assert.Equal(book.Id, reading.BookId);
        Assert.Equal(1, reading.CurrentChapter);
        Assert.Equal(Now, reading.StartedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_StartsInTheReadersDefaultMode()
    {
        var book = _books.Add(Book.Create("Dune", ["Frank Herbert"]));
        var reader = _users.Add(User.Create("Léa"));
        reader.ChangeDefaultReadingMode(ReadingMode.Surprise);

        await _handler.HandleAsync(new StartReadingCommand(reader.Id, book.Id), Cancellation);

        Assert.Equal(ReadingMode.Surprise, Assert.Single(_readings.Items).Mode);
    }

    [Fact]
    public async Task Handle_AlreadyRead_AddsTheBookAsFinished()
    {
        var book = _books.Add(Book.Create("Dune", ["Frank Herbert"]));
        var reader = _users.Add(User.Create("Léa"));

        await _handler.HandleAsync(new StartReadingCommand(reader.Id, book.Id, AlreadyRead: true), Cancellation);

        var reading = Assert.Single(_readings.Items);
        Assert.True(reading.IsFinished);
        Assert.Equal(Now, reading.FinishedAt);
    }

    [Fact]
    public async Task Handle_UnknownBook_ThrowsNotFound()
    {
        var reader = _users.Add(User.Create("Léa"));
        var command = new StartReadingCommand(reader.Id, BookId.New());

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Empty(_readings.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_BookAlreadyStarted_ThrowsConflict()
    {
        var book = _books.Add(Book.Create("Dune", ["Frank Herbert"]));
        var reader = _users.Add(User.Create("Léa"));
        _readings.Add(Reading.Start(reader.Id, book.Id, Now));

        await Assert.ThrowsAsync<ConflictException>(
            () => _handler.HandleAsync(new StartReadingCommand(reader.Id, book.Id), Cancellation));

        Assert.Single(_readings.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
