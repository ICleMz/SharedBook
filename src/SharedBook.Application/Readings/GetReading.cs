using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur demande où il en est dans un livre.</summary>
public sealed record GetReadingQuery(UserId ReaderId, BookId BookId);

/// <summary>La progression d'une lecture, telle qu'on la montre au lecteur.</summary>
public sealed record ReadingProgress(
    BookId BookId,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    ReadingMode Mode,
    Rating? Rating);

public sealed class GetReadingHandler(IReadingRepository readings)
{
    public async Task<ReadingProgress> HandleAsync(GetReadingQuery query, CancellationToken cancellationToken)
    {
        var reading = await readings.GetAsync(query.ReaderId, query.BookId, cancellationToken);

        return new ReadingProgress(
            reading.BookId,
            reading.LastFinishedChapter,
            reading.CurrentChapter,
            reading.StartedAt,
            reading.FinishedAt,
            reading.Mode,
            reading.Rating);
    }
}
