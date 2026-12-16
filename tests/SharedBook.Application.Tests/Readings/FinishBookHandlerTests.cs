using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

public sealed class FinishBookHandlerTests
{
    private readonly InMemoryReadingRepository _readings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FinishBookHandler _handler;

    private readonly UserId _readerId = UserId.New();
    private readonly BookId _bookId = BookId.New();

    public FinishBookHandlerTests() =>
        _handler = new FinishBookHandler(_readings, _unitOfWork, new FixedTimeProvider(Now));

    [Fact]
    public async Task Handle_FinishesTheBookToday()
    {
        var reading = ReadingAt(_readerId, _bookId, lastFinishedChapter: 7);
        _readings.Add(reading);

        await _handler.HandleAsync(new FinishBookCommand(_readerId, _bookId), Cancellation);

        Assert.True(reading.IsFinished);
        Assert.Equal(Now, reading.FinishedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_BookNotStarted_ThrowsNotFound()
    {
        var command = new FinishBookCommand(_readerId, _bookId);

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
