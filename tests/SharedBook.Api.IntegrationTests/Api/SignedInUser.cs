using System.Net.Http.Headers;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Authentication;
using SharedBook.Contracts.Friends;
using SharedBook.Contracts.Users;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>Un utilisateur connecté à l'API de test : son client HTTP porte déjà son jeton d'accès.</summary>
public sealed class SignedInUser(HttpClient client, UserId id, string displayName, string friendCode) : IDisposable
{
    public HttpClient Client => client;

    public UserId Id => id;

    public string DisplayName => displayName;

    public string FriendCode => friendCode;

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

        return new SignedInUser(client, new UserId(profile!.Id), displayName, profile.FriendCode);
    }

    /// <summary>Rend deux utilisateurs amis, comme dans l'app : l'un entre le code de l'autre, qui accepte.</summary>
    public static async Task MakeFriendsAsync(this SqlServerFixture database, SignedInUser user, SignedInUser otherUser)
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        (await user.Client.PostAsJsonAsync(
            "/friends/requests", new SendFriendRequestRequest(otherUser.FriendCode), cancellationToken))
            .EnsureSuccessStatusCode();
        (await otherUser.Client.PostAsync(
            $"/friends/requests/{user.Id.Value}/accept", null, cancellationToken))
            .EnsureSuccessStatusCode();
    }
}
