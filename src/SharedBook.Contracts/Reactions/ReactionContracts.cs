using System.Text.Json.Serialization;

namespace SharedBook.Contracts.Reactions;

/// <summary>Qui peut voir une réaction.</summary>
[JsonConverter(typeof(CamelCaseEnumConverter<ReactionVisibility>))]
public enum ReactionVisibility
{
    /// <summary>Moi seul.</summary>
    Private,

    /// <summary>Mes amis, une fois le chapitre terminé.</summary>
    Friends,
}

/// <summary>Les émotions proposées en réaction rapide : ❤️ 😂 😱 😭 😡.</summary>
[JsonConverter(typeof(CamelCaseEnumConverter<Emotion>))]
public enum Emotion
{
    Love,
    Laugh,
    Shock,
    Sadness,
    Anger,
}

/// <summary>
/// Le contenu d'une réaction. Le champ « type » dit de quel contenu il s'agit :
/// <c>{ "type": "emotion", "emotion": "love" }</c> ou <c>{ "type": "text", "text": "…" }</c>.
/// </summary>
/// <remarks>Les vocaux viendront avec le stockage des fichiers audio.</remarks>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(EmotionReactionContent), "emotion")]
[JsonDerivedType(typeof(TextReactionContent), "text")]
public abstract record ReactionContent;

public sealed record EmotionReactionContent(Emotion Emotion) : ReactionContent;

public sealed record TextReactionContent(string Text) : ReactionContent;

/// <summary>
/// Publier une réaction au chapitre indiqué dans l'adresse.
/// Sans visibilité, c'est celle choisie par défaut par l'auteur qui s'applique.
/// </summary>
public sealed record PostReactionRequest(ReactionContent Content, ReactionVisibility? Visibility = null);

public sealed record PostedReactionResponse(Guid Id);

/// <summary>Une réaction, avec le nom de son auteur.</summary>
public sealed record ReactionResponse(
    Guid Id,
    Guid AuthorId,
    string AuthorName,
    ReactionContent Content,
    ReactionVisibility Visibility,
    DateTimeOffset CreatedAt);
