namespace SharedBook.Mobile.Core.Session;

/// <summary>Les comptes externes avec lesquels on peut se connecter.</summary>
public enum ExternalProvider
{
    Google,
    Apple,
}

/// <summary>
/// Ce que le fournisseur remet à l'app : son jeton d'identité (que l'API vérifie), et le nom de la personne
/// quand il le donne (Apple ne le donne qu'à la toute première connexion).
/// </summary>
public sealed record ExternalCredential(string IdToken, string? DisplayName);

/// <summary>La connexion échoue côté fournisseur (pas de réseau, fournisseur mal configuré…), avec un message à afficher.</summary>
public sealed class ExternalSignInException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>
/// La connexion avec un compte Google ou Apple, vue par les view models. L'implémentation, propre à chaque
/// téléphone (le sélecteur de comptes d'Android, la feuille « Se connecter avec Apple » de l'iPhone), est dans
/// le projet SharedBook.Mobile.
/// </summary>
public interface IExternalSignIn
{
    /// <summary>
    /// Ce fournisseur est-il proposé sur cet appareil ? Apple ne l'est que sur iPhone ; Google, une fois ses
    /// identifiants clients déclarés.
    /// </summary>
    bool IsAvailable(ExternalProvider provider);

    /// <summary>Ouvre la connexion du fournisseur. Null si la personne a annulé.</summary>
    Task<ExternalCredential?> SignInAsync(ExternalProvider provider, CancellationToken cancellationToken);
}
