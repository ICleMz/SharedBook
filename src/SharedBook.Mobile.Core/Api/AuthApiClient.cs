using System.Net.Http.Json;
using SharedBook.Contracts.Authentication;

namespace SharedBook.Mobile.Core.Api;

/// <summary>Les routes de connexion de l'API. Elles n'ont pas besoin de jeton d'accès : c'est elles qui le donnent.</summary>
public interface IAuthApiClient
{
    Task<AuthTokensResponse> SignInForDevelopmentAsync(string displayName, CancellationToken cancellationToken);

    Task<AuthTokensResponse> SignInWithGoogleAsync(string idToken, CancellationToken cancellationToken);

    Task<AuthTokensResponse> SignInWithAppleAsync(string idToken, string? displayName, CancellationToken cancellationToken);

    Task<AuthTokensResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken);

    Task SignOutAsync(string refreshToken, CancellationToken cancellationToken);
}

public sealed class AuthApiClient(HttpClient httpClient) : IAuthApiClient
{
    public Task<AuthTokensResponse> SignInForDevelopmentAsync(string displayName, CancellationToken cancellationToken) =>
        PostAsync<AuthTokensResponse>("auth/dev", new DevelopmentSignInRequest(displayName), cancellationToken);

    public Task<AuthTokensResponse> SignInWithGoogleAsync(string idToken, CancellationToken cancellationToken) =>
        PostAsync<AuthTokensResponse>("auth/google", new SignInWithGoogleRequest(idToken), cancellationToken);

    public Task<AuthTokensResponse> SignInWithAppleAsync(string idToken, string? displayName, CancellationToken cancellationToken) =>
        PostAsync<AuthTokensResponse>("auth/apple", new SignInWithAppleRequest(idToken, displayName), cancellationToken);

    public Task<AuthTokensResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken) =>
        PostAsync<AuthTokensResponse>("auth/refresh", new RefreshSessionRequest(refreshToken), cancellationToken);

    public async Task SignOutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync("auth/sign-out", new SignOutRequest(refreshToken), cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
    }

    private async Task<T> PostAsync<T>(string uri, object body, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(uri, body, cancellationToken);
        return await response.ReadAsync<T>(cancellationToken);
    }
}
