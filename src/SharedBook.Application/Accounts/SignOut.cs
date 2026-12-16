using SharedBook.Application.Common;

namespace SharedBook.Application.Accounts;

/// <summary>L'utilisateur se déconnecte de cet appareil.</summary>
public sealed record SignOutCommand(string RefreshToken);

/// <summary>
/// Ferme la session de l'appareil : son jeton de rafraîchissement ne marchera plus.
/// Le jeton d'accès déjà émis reste valable jusqu'à son expiration, dans quelques minutes au plus.
/// </summary>
public sealed class SignOutHandler(ISessionRepository sessions, IUnitOfWork unitOfWork, TimeProvider timeProvider)
{
    public async Task HandleAsync(SignOutCommand command, CancellationToken cancellationToken)
    {
        var session = await sessions.FindByRefreshTokenHashAsync(
            RefreshTokens.Hash(command.RefreshToken ?? string.Empty),
            cancellationToken);

        // Une session inconnue ou déjà fermée n'est pas une erreur : le résultat voulu est atteint.
        if (session is null)
        {
            return;
        }

        session.Revoke(timeProvider.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
