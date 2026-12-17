namespace SharedBook.Mobile.Core.Session;

/// <summary>Les jetons de la session en cours, tels que l'app les garde entre deux lancements.</summary>
public sealed record StoredSession(string AccessToken, DateTimeOffset AccessTokenExpiresAt, string RefreshToken);

/// <summary>
/// Où l'app range la session. Sur le téléphone : le coffre-fort du système (Keychain sur iPhone, Keystore sur Android),
/// jamais un simple fichier, car le jeton de rafraîchissement ouvre le compte pendant 60 jours.
/// </summary>
public interface ISessionStore
{
    Task<StoredSession?> LoadAsync();

    Task SaveAsync(StoredSession session);

    Task ClearAsync();
}
