using SharedBook.Application.Common;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur note un livre qu'il a terminé, ou change sa note.</summary>
public sealed record RateBookCommand(UserId ReaderId, BookId BookId, int Stars);

public sealed class RateBookHandler(IReadingRepository readings, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(RateBookCommand command, CancellationToken cancellationToken)
    {
        var reading = await readings.GetAsync(command.ReaderId, command.BookId, cancellationToken);

        // De 1 à 5 étoiles, et seulement une fois le livre terminé : c'est le Domain qui le vérifie.
        reading.Rate(Rating.Of(command.Stars));

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
