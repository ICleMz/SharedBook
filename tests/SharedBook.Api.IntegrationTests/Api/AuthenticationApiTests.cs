using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Authentication;
using SharedBook.Contracts.Users;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// La connexion, vue de l'app : de vraies requêtes HTTP vers la vraie API, avec SQL Server derrière.
/// Seuls Google et Apple sont simulés.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class AuthenticationApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SignInWithGoogle_GivesAccessToTheProfile()
    {
        using var client = database.CreateApiClient();
        var tokens = await SignInAsync(client, database.Google.IssueTokenFor("Léa"));

        var profile = await GetProfileAsync(client, tokens.AccessToken);

        Assert.Equal("Léa", profile.DisplayName);
    }

    [Fact]
    public async Task SignInTwice_LeadsToTheSameAccount()
    {
        using var client = database.CreateApiClient();
        var firstIdToken = database.Google.IssueTokenFor("Léa");
        var secondIdToken = database.Google.IssueAnotherTokenFor(firstIdToken);

        var first = await GetProfileAsync(client, (await SignInAsync(client, firstIdToken)).AccessToken);
        var second = await GetProfileAsync(client, (await SignInAsync(client, secondIdToken)).AccessToken);

        Assert.Equal(first.Id, second.Id);
    }

    [Fact]
    public async Task SignInWithApple_TakesTheNameSentByTheApp_TheFirstTimeOnly()
    {
        // Apple ne met pas le nom dans son jeton : il ne le donne qu'une fois, à l'app, qui le transmet.
        using var client = database.CreateApiClient();
        var firstIdToken = database.Apple.IssueTokenFor(displayName: null);
        var laterIdToken = database.Apple.IssueAnotherTokenFor(firstIdToken);

        var first = await SignInWithAppleAsync(client, new SignInWithAppleRequest(firstIdToken, "Manon"));
        var later = await SignInWithAppleAsync(client, new SignInWithAppleRequest(laterIdToken));

        var firstProfile = await GetProfileAsync(client, first.AccessToken);
        var laterProfile = await GetProfileAsync(client, later.AccessToken);
        Assert.Equal("Manon", firstProfile.DisplayName);
        Assert.Equal(firstProfile.Id, laterProfile.Id); // le même compte, avec le même nom
        Assert.Equal("Manon", laterProfile.DisplayName);
    }

    [Fact]
    public async Task SignInWithApple_WithoutAName_UsesADefaultName()
    {
        using var client = database.CreateApiClient();

        var tokens = await SignInWithAppleAsync(client, new SignInWithAppleRequest(database.Apple.IssueTokenFor(displayName: null)));

        Assert.Equal("Lecteur", (await GetProfileAsync(client, tokens.AccessToken)).DisplayName);
    }

    [Fact]
    public async Task SignInWithApple_GoogleTokenIsRefused()
    {
        // Un jeton Google présenté comme un jeton Apple ne passe pas : chaque fournisseur a son vérificateur.
        using var client = database.CreateApiClient();

        var response = await client.PostAsJsonAsync(
            "/auth/apple",
            new SignInWithAppleRequest(database.Google.IssueTokenFor("Léa")),
            Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SignInWithGoogle_RejectedToken_Returns401WithAnExplanation()
    {
        using var client = database.CreateApiClient();

        var response = await client.PostAsJsonAsync("/auth/google", new SignInWithGoogleRequest("forged-token"), Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation);
        Assert.Equal("Connexion refusée", problem?.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not-a-real-token")]
    public async Task Profile_WithoutAValidAccessToken_Returns401(string? accessToken)
    {
        using var client = database.CreateApiClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/me");
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await client.SendAsync(request, Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_GivesNewTokens()
    {
        using var client = database.CreateApiClient();
        var tokens = await SignInAsync(client, database.Google.IssueTokenFor("Léa"));

        var refreshed = await PostAsync<AuthTokensResponse>(client, "/auth/refresh", new RefreshSessionRequest(tokens.RefreshToken));

        Assert.NotEqual(tokens.RefreshToken, refreshed.RefreshToken);
        Assert.Equal("Léa", (await GetProfileAsync(client, refreshed.AccessToken)).DisplayName);
    }

    [Fact]
    public async Task Refresh_WithAnAlreadyUsedToken_ClosesTheSession()
    {
        using var client = database.CreateApiClient();
        var tokens = await SignInAsync(client, database.Google.IssueTokenFor("Léa"));
        var refreshed = await PostAsync<AuthTokensResponse>(client, "/auth/refresh", new RefreshSessionRequest(tokens.RefreshToken));

        // Quelqu'un rejoue l'ancien jeton : refusé, et la session est fermée, même pour le jeton le plus récent.
        var replay = await client.PostAsJsonAsync("/auth/refresh", new RefreshSessionRequest(tokens.RefreshToken), Cancellation);
        var afterReplay = await client.PostAsJsonAsync("/auth/refresh", new RefreshSessionRequest(refreshed.RefreshToken), Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, replay.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReplay.StatusCode);
    }

    [Fact]
    public async Task SignOut_ThenRefresh_IsRefused()
    {
        using var client = database.CreateApiClient();
        var tokens = await SignInAsync(client, database.Google.IssueTokenFor("Léa"));

        var signOut = await client.PostAsJsonAsync("/auth/sign-out", new SignOutRequest(tokens.RefreshToken), Cancellation);
        var refresh = await client.PostAsJsonAsync("/auth/refresh", new RefreshSessionRequest(tokens.RefreshToken), Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task HealthCheck_IsOpenWithoutToken()
    {
        // Toutes les routes exigent une connexion… sauf celles qu'Aspire interroge pour surveiller l'API.
        using var client = database.CreateApiClient();

        var response = await client.GetAsync("/health", Cancellation);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static Task<AuthTokensResponse> SignInAsync(HttpClient client, string googleIdToken) =>
        PostAsync<AuthTokensResponse>(client, "/auth/google", new SignInWithGoogleRequest(googleIdToken));

    private static Task<AuthTokensResponse> SignInWithAppleAsync(HttpClient client, SignInWithAppleRequest request) =>
        PostAsync<AuthTokensResponse>(client, "/auth/apple", request);

    private static async Task<CurrentUserResponse> GetProfileAsync(HttpClient client, string accessToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        var response = await client.SendAsync(request, Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CurrentUserResponse>(Cancellation))!;
    }

    private static async Task<TResponse> PostAsync<TResponse>(HttpClient client, string uri, object body)
    {
        var response = await client.PostAsJsonAsync(uri, body, Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TResponse>(Cancellation))!;
    }
}
