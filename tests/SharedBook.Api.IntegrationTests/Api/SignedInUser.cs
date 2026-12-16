using System.Net.Http.Headers;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Authentication;
using SharedBook.Contracts.Users;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>Un utilisateur connecté à l'API de test : son client HTTP porte déjà son jeton d'accès.</summary>
public sealed class SignedInUser(HttpClient client, UserId id, string displayName) : IDisposable
{
    public HttpClient Client => client;

    public UserId Id => id;

    public string DisplayName => displayName;

    public void Dispose() => client.Dispose();
}

internal static class ApiTestExtensions
{
    /// <summary>Crée un compte en se connectant avec le faux Google, comme le ferait l'app.</summary>
    public static async Task<SignedInUser> SignInAsNewUserAsync(this SqlServerFixture database, string displayName)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var client = database.CreateApiClient();

        var signIn = await client.PostAsJsonAsync(
            "/auth/google",
            new SignInWithGoogleRequest(database.Google.IssueTokenFor(displayName)),
            cancellationToken);
        signIn.EnsureSuccessStatusCode();
        var tokens = await signIn.Content.ReadFromJsonAsync<AuthTokensResponse>(cancellationToken);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);
        var profile = await client.GetFromJsonAsync<CurrentUserResponse>("/me", cancellationToken);

        return new SignedInUser(client, new UserId(profile!.Id), displayName);
    }

    /// <summary>Rend deux utilisateurs amis, directement en base : l'API des amitiés n'existe pas encore.</summary>
    public static Task MakeFriendsAsync(this SqlServerFixture database, SignedInUser user, SignedInUser otherUser)
    {
        var friendship = Friendship.Request(user.Id, otherUser.Id, DateTimeOffset.UtcNow);
        friendship.Accept(otherUser.Id, DateTimeOffset.UtcNow);
        return database.SaveAsync(friendship);
    }
}
