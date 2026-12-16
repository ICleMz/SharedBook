using SharedBook.Application.Common;
using SharedBook.Application.Users;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Friendships;

/// <summary>Un lecteur demande quelqu'un en ami, grâce au code ami que cette personne lui a donné.</summary>
public sealed record SendFriendRequestCommand(UserId RequesterId, FriendCode FriendCode);

/// <param name="AreNowFriends">
/// Vrai si l'autre avait déjà envoyé une demande : la nouvelle demande l'a acceptée, ils sont amis tout de suite.
/// </param>
public sealed record SentFriendRequest(UserId UserId, string DisplayName, bool AreNowFriends);

public sealed class SendFriendRequestHandler(
    IUserRepository users,
    IFriendshipRepository friendships,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<SentFriendRequest> HandleAsync(SendFriendRequestCommand command, CancellationToken cancellationToken)
    {
        var addressee = await users.FindByFriendCodeAsync(command.FriendCode, cancellationToken)
            ?? throw new NotFoundException($"Aucun lecteur n'a le code ami {command.FriendCode}.");
        var now = timeProvider.GetUtcNow();

        var existing = await friendships.FindBetweenAsync(command.RequesterId, addressee.Id, cancellationToken);
        if (existing is null)
        {
            // Friendship.Request refuse aussi de s'ajouter soi-même (son propre code).
            friendships.Add(Friendship.Request(command.RequesterId, addressee.Id, now));
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new SentFriendRequest(addressee.Id, addressee.DisplayName, AreNowFriends: false);
        }

        if (existing.Status == FriendshipStatus.Accepted)
        {
            throw new ConflictException($"L'amitié avec {addressee.DisplayName} existe déjà.");
        }

        if (existing.RequesterId == command.RequesterId)
        {
            throw new ConflictException($"Une demande à {addressee.DisplayName} attend déjà sa réponse.");
        }

        // L'autre avait déjà demandé : répondre par une demande, c'est accepter la sienne.
        existing.Accept(command.RequesterId, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new SentFriendRequest(addressee.Id, addressee.DisplayName, AreNowFriends: true);
    }
}
