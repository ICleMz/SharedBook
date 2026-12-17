using System.Net;
using System.Net.Http.Headers;

namespace SharedBook.Mobile.Core.Session;

/// <summary>
/// Placé entre l'ApiClient et le réseau : joint le jeton d'accès à chaque requête.
/// Si l'API répond quand même 401, la session n'est plus valable : retour à l'écran de connexion.
/// </summary>
public sealed class AuthenticationHandler(SessionManager session) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var accessToken = await session.GetAccessTokenAsync(cancellationToken);
        if (accessToken is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        }

        var response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            await session.EndAsync();
        }

        return response;
    }
}
