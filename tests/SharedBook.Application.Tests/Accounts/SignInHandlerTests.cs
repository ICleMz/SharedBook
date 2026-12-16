using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Accounts;

public sealed class SignInHandlerTests
{
    private readonly FakeGoogleIdTokenValidator _google = new();
    private readonly InMemoryExternalLoginRepository _logins = new();
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemorySessionRepository _sessions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly SignInHandler _handler;

    public SignInHandlerTests() =>
        _handler = new SignInHandler(
            [_google], _logins, _users, _sessions, new FakeAccessTokenIssuer(), _unitOfWork, new FixedTimeProvider(Now));

    [Fact]
    public async Task Handle_FirstSignIn_CreatesTheAccount()
    {
        _google.Accept("google-token", subject: "109876", displayName: "Léa Martin");

        var tokens = await SignInAsync("google-token");

        var user = Assert.Single(_users.Items);
        Assert.Equal("Léa Martin", user.DisplayName);

        var login = Assert.Single(_logins.Items);
        Assert.Equal(user.Id, login.UserId);
        Assert.Equal("109876", login.Subject);

        Assert.Equal(FakeAccessTokenIssuer.TokenFor(user.Id), tokens.AccessToken);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_KnownIdentity_SignsIntoTheSameAccount()
    {
        _google.Accept("google-token", subject: "109876", displayName: "Léa Martin");
        var existingUser = _users.Add(User.Create("Léa"));
        _logins.Add(ExternalLogin.Link(existingUser.Id, LoginProvider.Google, "109876", Now));

        var tokens = await SignInAsync("google-token");

        Assert.Single(_users.Items);
        Assert.Equal(FakeAccessTokenIssuer.TokenFor(existingUser.Id), tokens.AccessToken);
    }

    [Fact]
    public async Task Handle_OpensASession_WithoutStoringTheRefreshToken()
    {
        _google.Accept("google-token", subject: "109876", displayName: "Léa");

        var tokens = await SignInAsync("google-token");

        // La base ne connaît que l'empreinte du jeton : le jeton lui-même n'est remis qu'à l'app.
        var session = Assert.Single(_sessions.Items);
        Assert.Equal(RefreshTokens.Hash(tokens.RefreshToken), session.RefreshTokenHash);
        Assert.NotEqual(tokens.RefreshToken, session.RefreshTokenHash);
        Assert.Equal(session.ExpiresAt, tokens.RefreshTokenExpiresAt);
        Assert.Equal(Now + FakeAccessTokenIssuer.Lifetime, tokens.AccessTokenExpiresAt);
    }

    [Fact]
    public async Task Handle_EachSignIn_OpensItsOwnSession()
    {
        // Une session par appareil : se connecter sur la tablette ne déconnecte pas le téléphone.
        _google.Accept("google-token", subject: "109876", displayName: "Léa");

        var phone = await SignInAsync("google-token");
        var tablet = await SignInAsync("google-token");

        Assert.Equal(2, _sessions.Items.Count);
        Assert.NotEqual(phone.RefreshToken, tablet.RefreshToken);
    }

    [Fact]
    public async Task Handle_InvalidToken_ThrowsAndSavesNothing()
    {
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync("forged-token"));

        Assert.Empty(_users.Items);
        Assert.Empty(_sessions.Items);
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Handle_MissingToken_Throws(string idToken) =>
        await Assert.ThrowsAsync<AuthenticationFailedException>(() => SignInAsync(idToken));

    [Theory]
    [InlineData(null, SignInHandler.DefaultDisplayName)]
    [InlineData("   ", SignInHandler.DefaultDisplayName)]
    [InlineData("  Léa  ", "Léa")]
    [InlineData("Marie-Léopoldine Alexandra de la Tour d'Auvergne-Lauraguais", "Marie-Léopoldine Alexandra de la Tour d'Auvergne-L")]
    public async Task Handle_AdaptsTheNameGivenByGoogle(string? googleName, string expectedName)
    {
        _google.Accept("google-token", subject: "109876", displayName: googleName);

        await SignInAsync("google-token");

        Assert.Equal(expectedName, Assert.Single(_users.Items).DisplayName);
    }

    private Task<AuthTokens> SignInAsync(string idToken) =>
        _handler.HandleAsync(new SignInCommand(LoginProvider.Google, idToken), Cancellation);
}
