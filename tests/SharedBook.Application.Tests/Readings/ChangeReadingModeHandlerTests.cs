using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

public sealed class ChangeReadingModeHandlerTests
{
    private readonly InMemoryReadingRepository _readings = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    [Fact]
    public async Task ChangeReadingMode_ChangesThisBookOnly()
    {
        var readerId = UserId.New();
        var thisBook = ReadingAt(readerId, BookId.New(), lastFinishedChapter: 2);
        var otherBook = ReadingAt(readerId, BookId.New(), lastFinishedChapter: 0);
        _readings.Add(thisBook);
        _readings.Add(otherBook);

        await new ChangeReadingModeHandler(_readings, _unitOfWork).HandleAsync(
            new ChangeReadingModeCommand(readerId, thisBook.BookId, ReadingMode.Everything),
            Cancellation);

        Assert.Equal(ReadingMode.Everything, thisBook.Mode);
        Assert.Equal(ReadingMode.Landmarks, otherBook.Mode);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task ChangeReadingMode_BookNotStarted_ThrowsNotFound()
    {
        var command = new ChangeReadingModeCommand(UserId.New(), BookId.New(), ReadingMode.Surprise);

        await Assert.ThrowsAsync<NotFoundException>(
            () => new ChangeReadingModeHandler(_readings, _unitOfWork).HandleAsync(command, Cancellation));
    }

    [Fact]
    public async Task ChangeDefaultReadingMode_ChangesTheReadersDefault()
    {
        var reader = _users.Add(User.Create("Léa"));

        await new ChangeDefaultReadingModeHandler(_users, _unitOfWork).HandleAsync(
            new ChangeDefaultReadingModeCommand(reader.Id, ReadingMode.Surprise),
            Cancellation);

        Assert.Equal(ReadingMode.Surprise, reader.DefaultReadingMode);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }
}
