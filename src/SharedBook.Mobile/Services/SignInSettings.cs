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
    public const string GoogleWebClientId = "";

    /// <summary>Le client de type « iOS », pour la connexion Google sur iPhone. L'API doit l'accepter aussi.</summary>
    public const string GoogleIosClientId = "";
}
