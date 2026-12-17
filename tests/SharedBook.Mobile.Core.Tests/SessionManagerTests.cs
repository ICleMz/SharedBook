using SharedBook.Mobile.Core.Session;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

public sealed class SessionManagerTests
{
    private readonly ManualTimeProvider _clock = new(Now);
    private readonly InMemorySessionStore _store = new();
    private readonly FakeAuthApi _authApi;
    private readonly SessionManager _session;

    public SessionManagerTests()
    {
        _authApi = new FakeAuthApi(_clock);
        _session = new SessionManager(_authApi, _store, _clock);
    }

    [Fact]
    public async Task SignIn_KeepsTheSessionForTheNextLaunch()
    {
        await _session.SignInForDevelopmentAsync("Léa", Cancellation);

        Assert.True(await _session.HasSessionAsync());
        Assert.NotNull(_store.Session);
    }

    [Fact]
    public async Task ValidAccessToken_IsUsedAsIs()
    {
        await _session.SignInForDevelopmentAsync("Léa", Cancellation);

        var token = await _session.GetAccessTokenAsync(Cancellation);

        Assert.Equal(_store.Session!.AccessToken, token);
        Assert.Equal(0, _authApi.RefreshCount);
    }

    [Fact]
    public async Task AccessTokenAboutToExpire_IsRenewedFirst()
    {
        await _session.SignInForDevelopmentAsync("Léa", Cancellation);
        var oldToken = _store.Session!.AccessToken;
        _clock.Now = Now.AddMinutes(14.5); // le jeton dure 15 minutes : il expire dans moins d'une minute

        var token = await _session.GetAccessTokenAsync(Cancellation);

        Assert.NotEqual(oldToken, token);
        Assert.Equal(1, _authApi.RefreshCount);
    }

    [Fact]
    public async Task SeveralRequestsAtOnce_RenewTheTokenOnlyOnce()
    {
        // L'API ferme la session si un jeton de rafraîchissement sert deux fois : un seul renouvellement doit partir.
        await _session.SignInForDevelopmentAsync("Léa", Cancellation);
        _clock.Now = Now.AddMinutes(20);

        var tokens = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _session.GetAccessTokenAsync(Cancellation)));

        Assert.Equal(1, _authApi.RefreshCount);
        Assert.Single(tokens.Distinct());
    }

    [Fact]
    public async Task RefusedRenewal_EndsTheSession()
    {
        await _session.SignInForDevelopmentAsync("Léa", Cancellation);
        _clock.Now = Now.AddMinutes(20);
        _authApi.RejectRefresh = true;
        var ended = false;
        _session.SessionEnded += (_, _) => ended = true;

        var token = await _session.GetAccessTokenAsync(Cancellation);

        Assert.Null(token);
        Assert.True(ended);
        Assert.Null(_store.Session);
    }
}
