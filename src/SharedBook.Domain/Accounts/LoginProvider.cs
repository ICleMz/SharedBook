namespace SharedBook.Domain.Accounts;

/// <summary>Les fournisseurs de connexion acceptés.</summary>
public enum LoginProvider
{
    Google,

    /// <summary>
    /// « Se connecter avec Apple ». Apple l'exige sur iPhone dès qu'une app propose une autre connexion externe.
    /// </summary>
    Apple,

    /// <summary>
    /// Une connexion par simple nom, pour développer et tester l'app sur son PC.
    /// Elle n'est active qu'en environnement de développement, jamais en production.
    /// </summary>
    Development,
}
