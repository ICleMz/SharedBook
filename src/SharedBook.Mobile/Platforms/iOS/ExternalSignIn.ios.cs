using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Services;

/// <summary>
/// Sur iPhone : « Se connecter avec Apple » par la feuille native du système, et Google par sa page de connexion,
/// ouverte dans une fenêtre sécurisée du système (ASWebAuthenticationSession) qui rappelle l'app.
/// </summary>
public sealed partial class ExternalSignIn
{
    private static readonly HttpClient GoogleTokenClient = new();

    private partial bool IsGoogleSupported => SignInSettings.GoogleIosClientId.Length > 0;

    private partial bool IsAppleSupported => OperatingSystem.IsIOSVersionAtLeast(13);

    private partial async Task<ExternalCredential?> SignInWithAppleAsync(CancellationToken cancellationToken)
    {
        WebAuthenticatorResult result;
        try
        {
            // On ne demande que le nom (pas l'email) : SharedBook n'en garde pas d'autre.
            result = await AppleSignInAuthenticator.Default.AuthenticateAsync(
                new AppleSignInAuthenticator.Options { IncludeFullNameScope = true, IncludeEmailScope = false });
        }
        catch (TaskCanceledException)
        {
            return null; // la personne a fermé la feuille
        }
        catch (Exception exception)
        {
            // Par exemple une app installée avec un compte Apple gratuit, qui n'a pas le droit à « Se connecter avec Apple ».
            throw new ExternalSignInException("La connexion avec Apple n'est pas disponible pour le moment.", exception);
        }

        if (string.IsNullOrEmpty(result.IdToken))
        {
            throw new ExternalSignInException("Apple n'a pas renvoyé de jeton d'identité.");
        }

        // Apple ne donne le nom qu'à la toute première connexion, et jamais dans le jeton : l'app le transmet à l'API.
        var name = result.Properties.TryGetValue("name", out var value) && !string.IsNullOrWhiteSpace(value) ? value : null;
        return new ExternalCredential(result.IdToken, name);
    }

    private partial async Task<ExternalCredential?> SignInWithGoogleAsync(CancellationToken cancellationToken)
    {
        var oauth = new GoogleOAuth(SignInSettings.GoogleIosClientId);
        var verifier = Pkce.NewVerifier();
        var state = Pkce.NewVerifier();

        WebAuthenticatorResult result;
        try
        {
            result = await WebAuthenticator.Default.AuthenticateAsync(oauth.AuthorizationUri(verifier, state), oauth.RedirectUri);
        }
        catch (TaskCanceledException)
        {
            return null; // la personne a fermé la page de Google
        }
        catch (Exception exception)
        {
            throw new ExternalSignInException("La connexion avec Google a échoué. Réessaie dans un instant.", exception);
        }

        // « state » revient tel quel : sinon, la réponse ne répond pas à notre demande.
        if (!result.Properties.TryGetValue("state", out var returnedState) || returnedState != state
            || !result.Properties.TryGetValue("code", out var code) || string.IsNullOrEmpty(code))
        {
            throw new ExternalSignInException("La réponse de Google est incomplète. Réessaie.");
        }

        return await oauth.ExchangeCodeAsync(GoogleTokenClient, code, verifier, cancellationToken);
    }
}
