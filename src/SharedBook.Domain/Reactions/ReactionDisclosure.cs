namespace SharedBook.Domain.Reactions;

/// <summary>Ce qu'un lecteur peut voir d'une réaction.</summary>
public enum ReactionDisclosure
{
    /// <summary>Rien, pas même son existence.</summary>
    Hidden,

    /// <summary>Qu'elle existe : son auteur, son chapitre, et s'il s'agit d'un vocal. Jamais son contenu.</summary>
    Landmark,

    /// <summary>Tout, contenu compris.</summary>
    Full,
}
