using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Tests.Fakes;

internal sealed class InMemoryExternalLoginRepository : IExternalLoginRepository
{
    public List<ExternalLogin> Items { get; } = [];

    public Task<ExternalLogin?> FindAsync(LoginProvider provider, string subject, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(login => login.Provider == provider && login.Subject == subject));

    public void Add(ExternalLogin login) => Items.Add(login);
}

internal sealed class InMemorySessionRepository : ISessionRepository
{
    public List<Session> Items { get; } = [];

    public Task<Session?> FindByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(session =>
            session.RefreshTokenHash == refreshTokenHash || session.PreviousRefreshTokenHash == refreshTokenHash));

    public void Add(Session session) => Items.Add(session);
}

/// <summary>Un faux Google : il n'accepte que les jetons qu'on lui a déclarés avec <see cref="Accept"/>.</summary>
internal sealed class FakeGoogleIdTokenValidator : IIdTokenValidator
{
    private readonly Dictionary<string, ExternalIdentity> _validTokens = [];

    public LoginProvider Provider => LoginProvider.Google;

    public void Accept(string idToken, string subject, string? displayName) =>
        _validTokens[idToken] = new ExternalIdentity(LoginProvider.Google, subject, displayName);

    public Task<ExternalIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken) =>
        _validTokens.TryGetValue(idToken, out var identity)
            ? Task.FromResult(identity)
            : throw new AuthenticationFailedException("Jeton refusé par le faux Google.");
}

/// <summary>Émet des jetons d'accès lisibles, qui disent pour qui ils ont été émis.</summary>
internal sealed class FakeAccessTokenIssuer : IAccessTokenIssuer
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(15);

    public static string TokenFor(UserId userId) => $"access-token-for-{userId.Value}";

    public AccessToken Issue(UserId userId, DateTimeOffset now) => new(TokenFor(userId), now + Lifetime);
}
