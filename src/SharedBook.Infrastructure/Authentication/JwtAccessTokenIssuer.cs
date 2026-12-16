using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SharedBook.Application.Accounts;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Authentication;

/// <summary>Émet les jetons d'accès de l'API au format JWT, signés avec la clé secrète de l'API.</summary>
internal sealed class JwtAccessTokenIssuer(IOptions<AccessTokenOptions> options) : IAccessTokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Issue(UserId userId, DateTimeOffset now)
    {
        var settings = options.Value;
        var expiresAt = now + settings.Lifetime;

        // Le jeton ne contient que l'identifiant de l'utilisateur (« sub ») : pas de nom, pas d'email.
        var token = _handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Claims = new Dictionary<string, object> { [JwtRegisteredClaimNames.Sub] = userId.Value.ToString() },
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = new SigningCredentials(settings.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        });

        return new AccessToken(token, expiresAt);
    }
}
