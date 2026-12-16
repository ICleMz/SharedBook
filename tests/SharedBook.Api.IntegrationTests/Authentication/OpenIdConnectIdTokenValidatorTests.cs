using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;
using SharedBook.Infrastructure.Authentication;

namespace SharedBook.Api.IntegrationTests.Authentication;

/// <summary>
/// La vraie vérification des jetons Google, sans Google : on joue son rôle avec nos propres clés RSA,
/// et on fabrique des jetons signés exactement comme il le ferait.
/// </summary>
public sealed class OpenIdConnectIdTokenValidatorTests
{
    private const string GoogleIssuer = "https://accounts.google.com";
    private const string OurClientId = "sharedbook.apps.googleusercontent.com";

    private static readonly RsaSecurityKey GoogleKey = CreateKey("google-key");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ValidToken_ReturnsTheIdentity()
    {
        var identity = await ValidateAsync(CreateToken(GoogleKey));

        Assert.Equal(LoginProvider.Google, identity.Provider);
        Assert.Equal("109876543210", identity.Subject);
        Assert.Equal("Léa Martin", identity.DisplayName);
    }

    [Fact]
    public async Task TokenIssuedForAnotherApp_IsRejected() =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => ValidateAsync(CreateToken(GoogleKey, audience: "another-app.apps.googleusercontent.com")));

    [Fact]
    public async Task TokenFromAnotherIssuer_IsRejected() =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => ValidateAsync(CreateToken(GoogleKey, issuer: "https://not-google.example.com")));

    [Fact]
    public async Task ExpiredToken_IsRejected() =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => ValidateAsync(CreateToken(GoogleKey, expires: DateTime.UtcNow.AddHours(-1))));

    [Fact]
    public async Task TokenSignedWithAnotherKey_IsRejected() =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => ValidateAsync(CreateToken(CreateKey("attacker-key"))));

    [Fact]
    public async Task TokenWithoutSubject_IsRejected() =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(
            () => ValidateAsync(CreateToken(GoogleKey, subject: null)));

    [Fact]
    public async Task NewProviderKey_IsFetchedAndAccepted()
    {
        // Google a changé de clé depuis notre dernière lecture : le validateur doit relire les clés, puis accepter.
        var newGoogleKey = CreateKey("google-key-2");
        var configurationManager = new RotatingConfigurationManager(
            before: ConfigurationWith(GoogleKey),
            after: ConfigurationWith(GoogleKey, newGoogleKey));
        var validator = new OpenIdConnectIdTokenValidator(
            LoginProvider.Google, configurationManager, [GoogleIssuer], [OurClientId]);

        var identity = await validator.ValidateAsync(CreateToken(newGoogleKey), Cancellation);

        Assert.Equal("109876543210", identity.Subject);
        Assert.True(configurationManager.WasRefreshed);
    }

    [Fact]
    public async Task NoClientIdConfigured_IsAServerError()
    {
        var validator = new OpenIdConnectIdTokenValidator(
            LoginProvider.Google,
            new StaticConfigurationManager<OpenIdConnectConfiguration>(ConfigurationWith(GoogleKey)),
            [GoogleIssuer],
            validAudiences: []);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => validator.ValidateAsync(CreateToken(GoogleKey), Cancellation));
    }

    private static Task<ExternalIdentity> ValidateAsync(string idToken) =>
        new OpenIdConnectIdTokenValidator(
                LoginProvider.Google,
                new StaticConfigurationManager<OpenIdConnectConfiguration>(ConfigurationWith(GoogleKey)),
                [GoogleIssuer],
                [OurClientId])
            .ValidateAsync(idToken, Cancellation);

    private static RsaSecurityKey CreateKey(string keyId) => new(RSA.Create(2048)) { KeyId = keyId };

    /// <summary>Ce que Google publie : la liste de ses clés publiques.</summary>
    private static OpenIdConnectConfiguration ConfigurationWith(params SecurityKey[] keys)
    {
        var configuration = new OpenIdConnectConfiguration();
        foreach (var key in keys)
        {
            configuration.SigningKeys.Add(key);
        }

        return configuration;
    }

    /// <summary>Fabrique un jeton d'identité, signé comme le ferait Google.</summary>
    private static string CreateToken(
        SecurityKey signingKey,
        string issuer = GoogleIssuer,
        string audience = OurClientId,
        DateTime? expires = null,
        string? subject = "109876543210")
    {
        var expiresAt = expires ?? DateTime.UtcNow.AddMinutes(30);
        var claims = new Dictionary<string, object> { ["name"] = "Léa Martin" };
        if (subject is not null)
        {
            claims[JwtRegisteredClaimNames.Sub] = subject;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Claims = claims,
            IssuedAt = expiresAt.AddHours(-1),
            NotBefore = expiresAt.AddHours(-1),
            Expires = expiresAt,
            SigningCredentials = new SigningCredentials(signingKey, SecurityAlgorithms.RsaSha256),
        });
    }

    /// <summary>Simule un fournisseur qui a changé de clés : la nouvelle n'apparaît qu'après une relecture.</summary>
    private sealed class RotatingConfigurationManager(
        OpenIdConnectConfiguration before,
        OpenIdConnectConfiguration after) : IConfigurationManager<OpenIdConnectConfiguration>
    {
        public bool WasRefreshed { get; private set; }

        public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel) =>
            Task.FromResult(WasRefreshed ? after : before);

        public void RequestRefresh() => WasRefreshed = true;
    }
}
