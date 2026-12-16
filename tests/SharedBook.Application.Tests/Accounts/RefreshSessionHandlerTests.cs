using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Accounts;

public sealed class RefreshSessionHandlerTests
{
    private readonly InMemorySessionRepository _sessions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly UserId _userId = UserId.New();

    [Fact]
    public async Task Handle_ReplacesTheRefreshToken_AndIssuesANewAccessToken()
    {
        var (refreshToken, session) = OpenSession();
        var later = Now.AddDays(3);

        var tokens = await RefreshAsync(refreshToken, at: later);

        Assert.NotEqual(refreshToken, tokens.RefreshToken);
        Assert.Equal(RefreshTokens.Hash(tokens.RefreshToken), session.RefreshTokenHash);
        Assert.Equal(FakeAccessTokenIssuer.TokenFor(_userId), tokens.AccessToken);
        Assert.Equal(later + Session.Lifetime, tokens.RefreshTokenExpiresAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_UnknownToken_Throws()
    {
        OpenSession();

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => RefreshAsync("unknown-token", at: Now));
    }

    [Fact]
    public async Task Handle_ExpiredSession_Throws()
    {
        var (refreshToken, session) = OpenSession();

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => RefreshAsync(refreshToken, at: session.ExpiresAt));

        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_ReusedToken_ClosesTheSession()
    {
        // Le jeton a déjà servi une fois. S'il revient, quelqu'un l'a copié : on ferme tout, même pour le vrai propriétaire.
        var (stolenToken, session) = OpenSession();
        var tokens = await RefreshAsync(stolenToken, at: Now);

        await Assert.ThrowsAsync<AuthenticationFailedException>(() => RefreshAsync(stolenToken, at: Now.AddMinutes(1)));

        Assert.Equal(Now.AddMinutes(1), session.RevokedAt);
        Assert.Equal(2, _unitOfWork.SaveCount);
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => RefreshAsync(tokens.RefreshToken, at: Now.AddMinutes(2)));
    }

    private (string RefreshToken, Session Session) OpenSession()
    {
        var (token, hash) = RefreshTokens.Generate();
        var session = Session.Open(_userId, hash, Now);
        _sessions.Add(session);
        return (token, session);
    }

    private Task<AuthTokens> RefreshAsync(string refreshToken, DateTimeOffset at) =>
        new RefreshSessionHandler(_sessions, new FakeAccessTokenIssuer(), _unitOfWork, new FixedTimeProvider(at))
            .HandleAsync(new RefreshSessionCommand(refreshToken), Cancellation);
}
