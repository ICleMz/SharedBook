using SharedBook.Application.Common;
using SharedBook.Domain.Books;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur termine le livre : toutes ses réactions deviennent visibles pour lui.</summary>
public sealed record FinishBookCommand(UserId ReaderId, BookId BookId);

public sealed class FinishBookHandler(IReadingRepository readings, IUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task HandleAsync(FinishBookCommand command, CancellationToken cancellationToken)
    {
        var reading = await readings.GetAsync(command.ReaderId, command.BookId, cancellationToken);

        reading.FinishBook(timeProvider.GetUtcNow());

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
