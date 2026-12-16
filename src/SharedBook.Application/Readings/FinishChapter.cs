using SharedBook.Application.Common;
using SharedBook.Domain.Books;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur termine un chapitre, ce qui débloque les réactions qui y sont placées.</summary>
public sealed record FinishChapterCommand(UserId ReaderId, BookId BookId, int Chapter);

public sealed class FinishChapterHandler(IReadingRepository readings, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(FinishChapterCommand command, CancellationToken cancellationToken)
    {
        var reading = await readings.GetAsync(command.ReaderId, command.BookId, cancellationToken);

        // Les règles (pas de retour en arrière, pas de chapitre 0…) sont dans le Domain, pas ici.
        reading.FinishChapter(command.Chapter);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
