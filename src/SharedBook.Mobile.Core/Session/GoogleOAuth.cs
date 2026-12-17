using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;

namespace SharedBook.Mobile.Core.Session;

/// <summary>
/// La connexion Google « dans le navigateur du système », utilisée sur iPhone : OAuth 2.0 avec un code d'autorisation
/// protégé par PKCE. L'app ouvre la page de Google, Google la rappelle avec un code, et l'app échange ce code contre
/// le jeton d'identité qu'elle présentera à l'API. Pas de secret dans l'app : PKCE le remplace.
/// </summary>
/// <param name="clientId">Le client OAuth « iOS » de SharedBook, créé dans la console Google Cloud.</param>
public sealed class GoogleOAuth(string clientId)
{
    public const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";

    public const string TokenEndpoint = "https://oauth2.googleapis.com/token";

    /// <summary>
    /// L'adresse de retour dans l'app. Pour un client iOS, Google impose le schéma tiré de l'identifiant client
    /// à l'envers : « 1234-abc.apps.googleusercontent.com » devient « com.googleusercontent.apps.1234-abc ».
    /// </summary>
    public Uri RedirectUri { get; } = new($"{string.Join('.', clientId.Split('.').Reverse())}:/oauth2redirect");

    /// <summary>La page de connexion de Google, pour ce vérificateur PKCE.</summary>
    public Uri AuthorizationUri(string codeVerifier, string state) =>
        new($"{AuthorizationEndpoint}?client_id={Uri.EscapeDataString(clientId)}"
            + $"&redirect_uri={Uri.EscapeDataString(RedirectUri.ToString())}"
            + "&response_type=code"
            + $"&scope={Uri.EscapeDataString("openid profile")}"
            + $"&code_challenge={Pkce.ChallengeFor(codeVerifier)}"
            + "&code_challenge_method=S256"
            + $"&state={Uri.EscapeDataString(state)}");

    /// <summary>Échange le code renvoyé par Google contre le jeton d'identité.</summary>
    public async Task<ExternalCredential> ExchangeCodeAsync(
        HttpClient httpClient,
        string code,
        string codeVerifier,
        CancellationToken cancellationToken)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = clientId,
            ["redirect_uri"] = RedirectUri.ToString(),
            ["code_verifier"] = codeVerifier,
            ["grant_type"] = "authorization_code",
        });

        using var response = await httpClient.PostAsync(TokenEndpoint, form, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new ExternalSignInException("Google a refusé la connexion. Réessaie dans un instant.");
        }

        var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
        return string.IsNullOrEmpty(tokens?.IdToken)
            ? throw new ExternalSignInException("Google n'a pas renvoyé de jeton d'identité.")
            : new ExternalCredential(tokens.IdToken, DisplayName: null); // le nom est dans le jeton, l'API le lit
    }

    private sealed record TokenResponse([property: JsonPropertyName("id_token")] string? IdToken);
}

/// <summary>
/// PKCE (RFC 7636) : l'app tire un secret à usage unique (le vérificateur) et n'en montre que l'empreinte à Google.
/// Seule elle peut ensuite échanger le code : quelqu'un qui l'intercepterait n'aurait pas le vérificateur.
/// </summary>
public static class Pkce
{
    /// <summary>Un vérificateur aléatoire : 32 octets tirés par un générateur cryptographique, encodés en base64url (43 caractères).</summary>
    public static string NewVerifier() => Base64Url(RandomNumberGenerator.GetBytes(32));

    /// <summary>L'empreinte du vérificateur : SHA-256, encodée en base64url.</summary>
    public static string ChallengeFor(string verifier) => Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
