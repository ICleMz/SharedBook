namespace SharedBook.Domain.Accounts;

/// <summary>Identifiant d'une session ouverte sur un appareil.</summary>
public readonly record struct SessionId(Guid Value)
{
    public static SessionId New() => new(Guid.CreateVersion7());
}
