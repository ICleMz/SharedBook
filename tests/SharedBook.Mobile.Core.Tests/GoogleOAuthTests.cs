using System.Net;
using System.Text;
using SharedBook.Mobile.Core.Session;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

public sealed class GoogleOAuthTests
{
    private const string ClientId = "1234-abcd.apps.googleusercontent.com";

    private readonly GoogleOAuth _oauth = new(ClientId);

    [Fact]
    public void RedirectUri_UsesTheClientIdReversed_AsGoogleRequiresForIos()
    {
        Assert.Equal("com.googleusercontent.apps.1234-abcd:/oauth2redirect", _oauth.RedirectUri.ToString());
    }

    [Fact]
    public void Pkce_ChallengeMatchesTheExampleOfTheStandard()
    {
        // L'exemple de l'annexe B de la RFC 7636.
        Assert.Equal("E9Melhoa2OwvFrEMTJguCHaoeK1t8URWbuGJSstw-cM", Pkce.ChallengeFor("dBjftJeZ4CVP-mB92K27uhbUJU1p1r_wW1gFWFOEjXk"));
    }

    [Fact]
    public void Pkce_VerifiersAreRandom_AndLongEnough()
    {
        var first = Pkce.NewVerifier();

        Assert.NotEqual(first, Pkce.NewVerifier());
        Assert.InRange(first.Length, 43, 128); // les bornes de la RFC 7636
        Assert.Matches("^[A-Za-z0-9_-]+$", first);
    }

    [Fact]
    public void AuthorizationUri_AsksForACodeProtectedByPkce()
    {
        var query = _oauth.AuthorizationUri("verifier", "state-42").Query;

        Assert.Contains($"client_id={Uri.EscapeDataString(ClientId)}", query);
        Assert.Contains("response_type=code", query);
        Assert.Contains("scope=openid%20profile", query);
        Assert.Contains($"code_challenge={Pkce.ChallengeFor("verifier")}", query);
        Assert.Contains("code_challenge_method=S256", query);
        Assert.Contains("state=state-42", query);
    }

    [Fact]
    public async Task ExchangeCode_SendsTheVerifier_AndReturnsTheIdToken()
    {
        var handler = new RecordingHandler(HttpStatusCode.OK, """{ "access_token": "a", "id_token": "the-id-token" }""");
        using var httpClient = new HttpClient(handler);

        var credential = await _oauth.ExchangeCodeAsync(httpClient, "the-code", "the-verifier", Cancellation);

        Assert.Equal("the-id-token", credential.IdToken);
        Assert.Equal(GoogleOAuth.TokenEndpoint, handler.Address?.ToString());
        Assert.Contains("code=the-code", handler.Body);
        Assert.Contains("code_verifier=the-verifier", handler.Body);
        Assert.Contains("grant_type=authorization_code", handler.Body);
    }

    [Fact]
    public async Task ExchangeCode_RefusedByGoogle_ExplainsIt()
    {
        using var httpClient = new HttpClient(new RecordingHandler(HttpStatusCode.BadRequest, """{ "error": "invalid_grant" }"""));

        await Assert.ThrowsAsync<ExternalSignInException>(() =>
            _oauth.ExchangeCodeAsync(httpClient, "used-code", "the-verifier", Cancellation));
    }

    /// <summary>Répond toujours la même chose, et retient l'adresse et le corps de la requête.</summary>
    private sealed class RecordingHandler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        public Uri? Address { get; private set; }

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Address = request.RequestUri;
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
