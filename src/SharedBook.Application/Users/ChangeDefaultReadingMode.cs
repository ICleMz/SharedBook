using SharedBook.Application.Common;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Users;

/// <summary>
/// Un lecteur choisit le mode de lecture de ses prochains livres. Les livres déjà commencés gardent le leur.
/// </summary>
public sealed record ChangeDefaultReadingModeCommand(UserId UserId, ReadingMode Mode);

public sealed class ChangeDefaultReadingModeHandler(IUserRepository users, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(ChangeDefaultReadingModeCommand command, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(command.UserId, cancellationToken)
            ?? throw new NotFoundException("Ce compte n'existe pas.");

        user.ChangeDefaultReadingMode(command.Mode);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
