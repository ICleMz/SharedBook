using SharedBook.Application.Common;

namespace SharedBook.Application.Accounts;

/// <summary>Le jeton d'accès a expiré : l'app présente son jeton de rafraîchissement pour en obtenir un nouveau.</summary>
public sealed record RefreshSessionCommand(string RefreshToken);

/// <summary>
/// Prolonge une session. Le jeton de rafraîchissement est remplacé à chaque fois (rotation) :
/// si un ancien jeton est présenté de nouveau, il a sans doute été volé, et la session est fermée par précaution.
/// </summary>
/// <remarks>
/// Conséquence pour l'app : elle ne doit jamais lancer deux rafraîchissements en même temps,
/// sinon le second présenterait un jeton déjà remplacé.
/// </remarks>
public sealed class RefreshSessionHandler(
    ISessionRepository sessions,
    IAccessTokenIssuer accessTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<AuthTokens> HandleAsync(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        var presentedHash = RefreshTokens.Hash(command.RefreshToken ?? string.Empty);
        var session = await sessions.FindByRefreshTokenHashAsync(presentedHash, cancellationToken)
            ?? throw new AuthenticationFailedException("Session inconnue : il faut se reconnecter.");
        var now = timeProvider.GetUtcNow();

        if (session.IsReplacedToken(presentedHash))
        {
            // On enregistre la fermeture AVANT de refuser : sinon, l'exception l'annulerait.
            session.Revoke(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            throw new AuthenticationFailedException("Ce jeton a déjà été utilisé : la session est fermée par précaution.");
        }

        if (!session.IsActive(now))
        {
            throw new AuthenticationFailedException("Session fermée ou expirée : il faut se reconnecter.");
        }

        var (refreshToken, refreshTokenHash) = RefreshTokens.Generate();
        session.Rotate(refreshTokenHash, now);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return AuthTokens.For(accessTokens.Issue(session.UserId, now), refreshToken, session);
    }
}
