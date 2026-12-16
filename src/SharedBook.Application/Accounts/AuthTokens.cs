using SharedBook.Domain.Accounts;

namespace SharedBook.Application.Accounts;

/// <summary>
/// Ce que l'app reçoit à la connexion : un jeton d'accès de courte durée, pour appeler l'API,
/// et un jeton de rafraîchissement, pour en obtenir un nouveau sans repasser par Google.
/// </summary>
public sealed record AuthTokens(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt)
{
    internal static AuthTokens For(AccessToken accessToken, string refreshToken, Session session) =>
        new(accessToken.Value, accessToken.ExpiresAt, refreshToken, session.ExpiresAt);
}
