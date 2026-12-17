namespace SharedBook.Domain.Accounts;

/// <summary>Les fournisseurs de connexion acceptés. Apple viendra s'ajouter ici.</summary>
public enum LoginProvider
{
    Google,

    /// <summary>
    /// Une connexion par simple nom, pour développer et tester l'app sur son PC.
    /// Elle n'est active qu'en environnement de développement, jamais en production.
    /// </summary>
    Development,
}
