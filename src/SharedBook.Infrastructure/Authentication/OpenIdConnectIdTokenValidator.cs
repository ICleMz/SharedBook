using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;

namespace SharedBook.Infrastructure.Authentication;

/// <summary>
/// Vérifie un jeton d'identité OpenID Connect : signé par le fournisseur, émis pour notre app, pas expiré.
/// Google et Apple suivent tous les deux cette norme : seul le réglage change d'un fournisseur à l'autre.
/// </summary>
/// <param name="configurationManager">
/// Récupère les clés publiques du fournisseur et les garde en cache. Le fournisseur les change régulièrement.
/// </param>
public sealed class OpenIdConnectIdTokenValidator(
    LoginProvider provider,
    IConfigurationManager<OpenIdConnectConfiguration> configurationManager,
    IReadOnlyList<string> validIssuers,
    IReadOnlyList<string> validAudiences) : IIdTokenValidator
{
    private readonly JsonWebTokenHandler _handler = new();

    public LoginProvider Provider => provider;

    public async Task<ExternalIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        if (validAudiences.Count == 0)
        {
            // Une erreur de réglage du serveur, pas de l'utilisateur : elle doit se voir (erreur 500).
            throw new InvalidOperationException(
                $"La connexion {provider} n'est pas configurée : aucun identifiant client n'est déclaré.");
        }

        var result = await ValidateTokenAsync(idToken, cancellationToken);

        // Le fournisseur a peut-être changé de clés depuis notre dernière lecture : on les relit, et on réessaie une fois.
        if (result.Exception is SecurityTokenSignatureKeyNotFoundException)
        {
            configurationManager.RequestRefresh();
            result = await ValidateTokenAsync(idToken, cancellationToken);
        }

        if (!result.IsValid
            || !result.Claims.TryGetValue(JwtRegisteredClaimNames.Sub, out var subject)
            || subject is not string { Length: > 0 } subjectValue)
        {
            throw new AuthenticationFailedException("Le jeton de connexion est invalide ou expiré.");
        }

        var name = result.Claims.TryGetValue("name", out var value) ? value as string : null;
        return new ExternalIdentity(provider, subjectValue, name);
    }

    private async Task<TokenValidationResult> ValidateTokenAsync(string idToken, CancellationToken cancellationToken)
    {
        var configuration = await configurationManager.GetConfigurationAsync(cancellationToken);

        return await _handler.ValidateTokenAsync(idToken, new TokenValidationParameters
        {
            ValidIssuers = validIssuers,
            ValidAudiences = validAudiences,
            IssuerSigningKeys = configuration.SigningKeys,
        });
    }
}
