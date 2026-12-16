namespace SharedBook.Domain.Reactions;

/// <summary>Identifiant d'une réaction.</summary>
public readonly record struct ReactionId(Guid Value)
{
    public static ReactionId New() => new(Guid.CreateVersion7());
}
