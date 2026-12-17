using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Services;

/// <summary>
/// La version Windows ne sert qu'à tester l'app sur le PC : elle se connecte avec la connexion de développement.
/// </summary>
public sealed partial class ExternalSignIn
{
    private partial bool IsGoogleSupported => false;

    private partial bool IsAppleSupported => false;

    private partial Task<ExternalCredential?> SignInWithGoogleAsync(CancellationToken cancellationToken) =>
        throw new ExternalSignInException("La connexion Google n'est pas proposée sur Windows.");

    private partial Task<ExternalCredential?> SignInWithAppleAsync(CancellationToken cancellationToken) =>
        throw new ExternalSignInException("« Se connecter avec Apple » n'est proposé que sur iPhone.");
}
