using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Books;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Readings;

public sealed class GetReadingHandlerTests
{
    private readonly InMemoryReadingRepository _readings = new();
    private readonly GetReadingHandler _handler;

    private readonly UserId _readerId = UserId.New();
    private readonly BookId _bookId = BookId.New();

    public GetReadingHandlerTests() => _handler = new GetReadingHandler(_readings);

    [Fact]
    public async Task Handle_ReturnsTheProgress()
    {
        _readings.Add(ReadingAt(_readerId, _bookId, lastFinishedChapter: 4));

        var progress = await _handler.HandleAsync(new GetReadingQuery(_readerId, _bookId), Cancellation);

        Assert.Equal(_bookId, progress.BookId);
        Assert.Equal(4, progress.LastFinishedChapter);
        Assert.Equal(5, progress.CurrentChapter);
        Assert.Equal(Now, progress.StartedAt);
        Assert.Null(progress.FinishedAt);
    }

    [Fact]
    public async Task Handle_BookNotStarted_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new GetReadingQuery(_readerId, _bookId), Cancellation));
}
