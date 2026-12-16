using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Common;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

public sealed class FinishChapterHandlerTests
{
    private readonly InMemoryReadingRepository _readings = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FinishChapterHandler _handler;

    private readonly UserId _readerId = UserId.New();
    private readonly BookId _bookId = BookId.New();

    public FinishChapterHandlerTests() => _handler = new FinishChapterHandler(_readings, _unitOfWork);

    [Fact]
    public async Task Handle_RecordsTheProgress()
    {
        var reading = ReadingAt(_readerId, _bookId, lastFinishedChapter: 2);
        _readings.Add(reading);

        await _handler.HandleAsync(new FinishChapterCommand(_readerId, _bookId, Chapter: 3), Cancellation);

        Assert.Equal(3, reading.LastFinishedChapter);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_BookNotStarted_ThrowsNotFound()
    {
        var command = new FinishChapterCommand(_readerId, _bookId, Chapter: 1);

        await Assert.ThrowsAsync<NotFoundException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ChapterAlreadyFinished_ThrowsAndSavesNothing()
    {
        // Le gestionnaire ne réécrit pas les règles : c'est le Domain qui refuse, et l'erreur remonte telle quelle.
        _readings.Add(ReadingAt(_readerId, _bookId, lastFinishedChapter: 5));
        var command = new FinishChapterCommand(_readerId, _bookId, Chapter: 4);

        await Assert.ThrowsAsync<DomainException>(() => _handler.HandleAsync(command, Cancellation));

        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
