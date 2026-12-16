namespace SharedBook.Domain.Users;

/// <summary>
/// Identifiant d'un utilisateur. Un type dédié plutôt qu'un simple Guid :
/// le compilateur refuse qu'on passe un BookId là où on attend un UserId.
/// </summary>
public readonly record struct UserId(Guid Value)
{
    /// <summary>Crée un nouvel identifiant. Les Guid version 7 sont triés par date, ce qui plaît aux index SQL.</summary>
    public static UserId New() => new(Guid.CreateVersion7());
}
