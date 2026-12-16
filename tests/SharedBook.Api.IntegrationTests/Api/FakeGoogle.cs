using System.Collections.Concurrent;
using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// Remplace Google pendant les tests : on ne peut pas obtenir de vrais jetons Google sans un vrai compte.
/// Il n'accepte que les jetons qu'on lui a déclarés. La vraie vérification est testée à part,
/// dans OpenIdConnectIdTokenValidatorTests.
/// </summary>
public sealed class FakeGoogle : IIdTokenValidator
{
    private readonly ConcurrentDictionary<string, ExternalIdentity> _validTokens = new();

    public LoginProvider Provider => LoginProvider.Google;

    /// <summary>Crée un jeton que le faux Google acceptera, pour une personne inédite.</summary>
    public string IssueTokenFor(string displayName)
    {
        var idToken = $"google-id-token-{Guid.NewGuid()}";
        _validTokens[idToken] = new ExternalIdentity(LoginProvider.Google, Guid.NewGuid().ToString(), displayName);
        return idToken;
    }

    /// <summary>Crée un autre jeton pour la même personne : comme une nouvelle connexion, sur un autre appareil.</summary>
    public string IssueAnotherTokenFor(string idToken)
    {
        var anotherIdToken = $"google-id-token-{Guid.NewGuid()}";
        _validTokens[anotherIdToken] = _validTokens[idToken];
        return anotherIdToken;
    }

    public Task<ExternalIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken) =>
        _validTokens.TryGetValue(idToken, out var identity)
            ? Task.FromResult(identity)
            : throw new AuthenticationFailedException("Jeton refusé par le faux Google.");
}
