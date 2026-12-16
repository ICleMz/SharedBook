namespace SharedBook.Domain.Readings;

/// <summary>Identifiant d'une lecture.</summary>
public readonly record struct ReadingId(Guid Value)
{
    public static ReadingId New() => new(Guid.CreateVersion7());
}
