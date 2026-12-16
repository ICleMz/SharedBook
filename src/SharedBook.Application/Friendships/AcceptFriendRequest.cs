using SharedBook.Application.Common;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Friendships;

/// <summary>Un lecteur accepte la demande d'ami que quelqu'un lui a envoyée.</summary>
public sealed record AcceptFriendRequestCommand(UserId UserId, UserId RequesterId);

public sealed class AcceptFriendRequestHandler(
    IFriendshipRepository friendships,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task HandleAsync(AcceptFriendRequestCommand command, CancellationToken cancellationToken)
    {
        var friendship = await friendships.FindBetweenAsync(command.UserId, command.RequesterId, cancellationToken);
        if (friendship is null || friendship.Status != FriendshipStatus.Pending)
        {
            throw new NotFoundException("Aucune demande d'ami en attente avec cette personne.");
        }

        // Le Domain vérifie que c'est bien le destinataire qui accepte, pas celui qui a demandé.
        friendship.Accept(command.UserId, timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
