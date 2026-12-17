using SharedBook.Application.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Users;

/// <summary>L'utilisateur connecté demande son propre profil.</summary>
public sealed record GetCurrentUserQuery(UserId UserId);

public sealed record CurrentUser(
    UserId Id,
    string DisplayName,
    ReactionVisibility DefaultVisibility,
    ReadingMode DefaultReadingMode,
    FriendCode FriendCode);

public sealed class GetCurrentUserHandler(IUserRepository users)
{
    public async Task<CurrentUser> HandleAsync(GetCurrentUserQuery query, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(query.UserId, cancellationToken)
            ?? throw new NotFoundException("Ce compte n'existe pas.");

        return new CurrentUser(user.Id, user.DisplayName, user.DefaultVisibility, user.DefaultReadingMode, user.FriendCode);
    }
}
