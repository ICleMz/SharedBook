using Microsoft.EntityFrameworkCore;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.UseCases;

/// <summary>
/// Les cas d'usage de lecture, de bout en bout : vrais gestionnaires, vrais dépôts, vraie base.
/// Les tests unitaires vérifient la logique ; ceux-ci vérifient que tout est bien branché.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ReadingUseCasesTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReadingProgress_IsSaved()
    {
        var (lea, book) = await CreateReaderAndBookAsync();

        await database.RunAsync<StartReadingHandler, ReadingId>(
            handler => handler.HandleAsync(new StartReadingCommand(lea.Id, book.Id), Cancellation));
        await database.RunAsync<FinishChapterHandler>(
            handler => handler.HandleAsync(new FinishChapterCommand(lea.Id, book.Id, Chapter: 4), Cancellation));
        await database.RunAsync<FinishBookHandler>(
            handler => handler.HandleAsync(new FinishBookCommand(lea.Id, book.Id), Cancellation));

        await using var dbContext = database.CreateDbContext();
        var reading = await dbContext.Readings.SingleAsync(
            r => r.UserId == lea.Id && r.BookId == book.Id,
            Cancellation);
        Assert.Equal(4, reading.LastFinishedChapter);
        Assert.True(reading.IsFinished);
    }

    [Fact]
    public async Task StartingTheSameBookTwice_IsAConflict()
    {
        var (lea, book) = await CreateReaderAndBookAsync();
        var command = new StartReadingCommand(lea.Id, book.Id);

        await database.RunAsync<StartReadingHandler, ReadingId>(handler => handler.HandleAsync(command, Cancellation));

        await Assert.ThrowsAsync<ConflictException>(
            () => database.RunAsync<StartReadingHandler, ReadingId>(handler => handler.HandleAsync(command, Cancellation)));
    }

    private async Task<(User Reader, Book Book)> CreateReaderAndBookAsync()
    {
        var reader = User.Create("Léa");
        var book = Book.Create("Le Petit Prince", ["Antoine de Saint-Exupéry"]);
        await database.SaveAsync(reader, book);
        return (reader, book);
    }
}
