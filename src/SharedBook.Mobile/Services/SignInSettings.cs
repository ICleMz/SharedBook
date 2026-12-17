namespace SharedBook.Mobile.Services;

/// <summary>
/// Les identifiants clients OAuth de SharedBook, créés dans la console Google Cloud (voir le README).
/// Ce ne sont pas des secrets : ils disent seulement à Google quelle app demande la connexion. Tant qu'ils sont vides,
/// le bouton « Continuer avec Google » reste désactivé.
/// </summary>
internal static class SignInSettings
{
    /// <summary>
    /// Le client de type « Application Web ». Sur Android, c'est pour lui que Google émet le jeton d'identité
    /// (le « serverClientId ») : l'API doit donc l'accepter (Authentication:Google:ClientIds).
    /// </summary>
    public const string GoogleWebClientId = "381526621177-7c64un2n6oi8tqqo3oa0hhmoon4sbdb3.apps.googleusercontent.com";

    /// <summary>
    /// Le client de type « iOS », pour la connexion Google sur iPhone. L'API doit l'accepter aussi, et son schéma de
    /// retour (l'identifiant à l'envers) est déclaré dans Platforms/iOS/Info.plist.
    /// </summary>
    public const string GoogleIosClientId = "381526621177-pacb6kvujal7hdukodrc3avui5tt6l21.apps.googleusercontent.com";
}
