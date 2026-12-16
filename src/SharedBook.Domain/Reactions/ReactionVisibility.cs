namespace SharedBook.Domain.Reactions;

/// <summary>Qui peut voir une réaction.</summary>
/// <remarks>Les listes de personnes choisies (V2) et le public (plus tard) viendront s'ajouter ici.</remarks>
public enum ReactionVisibility
{
    /// <summary>Moi seul : un journal de lecture privé.</summary>
    Private,

    /// <summary>Tous mes amis.</summary>
    Friends,
}
