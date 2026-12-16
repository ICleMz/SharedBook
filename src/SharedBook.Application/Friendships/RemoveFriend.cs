using SharedBook.Application.Common;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Friendships;

/// <summary>
/// Un lecteur supprime son lien avec quelqu'un : refuser une demande reçue, annuler une demande envoyée
/// ou retirer un ami reviennent au même. Les réactions de chacun redeviennent invisibles pour l'autre.
/// </summary>
public sealed record RemoveFriendCommand(UserId UserId, UserId OtherUserId);

public sealed class RemoveFriendHandler(IFriendshipRepository friendships, IUnitOfWork unitOfWork)
{
    public async Task HandleAsync(RemoveFriendCommand command, CancellationToken cancellationToken)
    {
        var friendship = await friendships.FindBetweenAsync(command.UserId, command.OtherUserId, cancellationToken)
            ?? throw new NotFoundException("Aucun lien avec cette personne.");

        friendships.Remove(friendship);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
