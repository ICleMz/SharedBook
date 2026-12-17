using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Services;

/// <summary>
/// La connexion avec Google ou Apple. Chaque téléphone a sa façon de faire, dans Platforms : le sélecteur de comptes
/// d'Android (Credential Manager) ; sur iPhone, la feuille « Se connecter avec Apple » et la page de Google.
/// </summary>
public sealed partial class ExternalSignIn : IExternalSignIn
{
    public bool IsAvailable(ExternalProvider provider) => provider switch
    {
        ExternalProvider.Google => IsGoogleSupported,
        ExternalProvider.Apple => IsAppleSupported,
        _ => false,
    };

    public Task<ExternalCredential?> SignInAsync(ExternalProvider provider, CancellationToken cancellationToken)
    {
        if (!IsAvailable(provider))
        {
            throw new ExternalSignInException("Cette connexion n'est pas disponible sur cet appareil.");
        }

        return provider == ExternalProvider.Apple
            ? SignInWithAppleAsync(cancellationToken)
            : SignInWithGoogleAsync(cancellationToken);
    }

    private partial bool IsGoogleSupported { get; }

    private partial bool IsAppleSupported { get; }

    private partial Task<ExternalCredential?> SignInWithGoogleAsync(CancellationToken cancellationToken);

    private partial Task<ExternalCredential?> SignInWithAppleAsync(CancellationToken cancellationToken);
}
