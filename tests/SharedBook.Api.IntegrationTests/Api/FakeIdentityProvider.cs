using System.Collections.Concurrent;
using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// Remplace Google ou Apple pendant les tests : on ne peut pas obtenir de vrais jetons sans un vrai compte.
/// Il n'accepte que les jetons qu'on lui a déclarés. La vraie vérification est testée à part,
/// dans OpenIdConnectIdTokenValidatorTests.
/// </summary>
public sealed class FakeIdentityProvider(LoginProvider provider) : IIdTokenValidator
{
    private readonly ConcurrentDictionary<string, ExternalIdentity> _validTokens = new();

    public LoginProvider Provider => provider;

    /// <summary>
    /// Crée un jeton que le faux fournisseur acceptera, pour une personne inédite. Sans nom, comme chez Apple,
    /// qui ne met jamais le nom dans son jeton.
    /// </summary>
    public string IssueTokenFor(string? displayName)
    {
        var idToken = $"{provider}-id-token-{Guid.NewGuid()}".ToLowerInvariant();
        _validTokens[idToken] = new ExternalIdentity(provider, Guid.NewGuid().ToString(), displayName);
        return idToken;
    }

    /// <summary>Crée un autre jeton pour la même personne : comme une nouvelle connexion, sur un autre appareil.</summary>
    public string IssueAnotherTokenFor(string idToken)
    {
        var anotherIdToken = $"{provider}-id-token-{Guid.NewGuid()}".ToLowerInvariant();
        _validTokens[anotherIdToken] = _validTokens[idToken];
        return anotherIdToken;
    }

    public Task<ExternalIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken) =>
        _validTokens.TryGetValue(idToken, out var identity)
            ? Task.FromResult(identity)
            : throw new AuthenticationFailedException($"Jeton refusé par le faux {provider}.");
}
