using SharedBook.Application.Common;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur change, pour ce livre, ce qu'il voit à l'avance des réactions de ses amis.</summary>
public sealed record ChangeReadingModeCommand(UserId ReaderId, BookId BookId, ReadingMode Mode);

public sealed class ChangeReadingModeHandler(IReadingRepository readings, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(ChangeReadingModeCommand command, CancellationToken cancellationToken)
    {
        var reading = await readings.GetAsync(command.ReaderId, command.BookId, cancellationToken);

        reading.ChangeMode(command.Mode);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
