using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>Un lecteur commence un livre.</summary>
public sealed record StartReadingCommand(UserId ReaderId, BookId BookId);

// Un cas d'usage = une commande (ce qu'on demande) + un gestionnaire (comment on le fait).
// Le gestionnaire orchestre : il charge, appelle le Domain qui applique les règles, puis enregistre.
public sealed class StartReadingHandler(
    IBookRepository books,
    IReadingRepository readings,
    IUserRepository users,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<ReadingId> HandleAsync(StartReadingCommand command, CancellationToken cancellationToken)
    {
        if (!await books.ExistsAsync(command.BookId, cancellationToken))
        {
            throw new NotFoundException("Ce livre n'existe pas.");
        }

        // La base refuse aussi deux lectures du même livre, mais on préfère une erreur claire.
        if (await readings.FindAsync(command.ReaderId, command.BookId, cancellationToken) is not null)
        {
            throw new ConflictException("Ce livre a déjà été commencé.");
        }

        var reader = await users.FindAsync(command.ReaderId, cancellationToken)
            ?? throw new NotFoundException("Ce compte n'existe pas.");

        // Le livre démarre dans le mode que le lecteur a choisi pour ses nouveaux livres.
        var reading = Reading.Start(command.ReaderId, command.BookId, timeProvider.GetUtcNow(), reader.DefaultReadingMode);
        readings.Add(reading);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reading.Id;
    }
}
