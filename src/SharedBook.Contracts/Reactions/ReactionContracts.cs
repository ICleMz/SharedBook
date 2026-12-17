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
/// <c>{ "type": "emotion", "emotion": "love" }</c>, <c>{ "type": "text", "text": "…" }</c>
/// ou <c>{ "type": "voice", "durationMs": 42000 }</c>.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(EmotionReactionContent), "emotion")]
[JsonDerivedType(typeof(TextReactionContent), "text")]
[JsonDerivedType(typeof(VoiceReactionContent), "voice")]
public abstract record ReactionContent;

public sealed record EmotionReactionContent(Emotion Emotion) : ReactionContent;

public sealed record TextReactionContent(string Text) : ReactionContent;

/// <summary>
/// Un vocal, tel que l'API le décrit : sa durée, en millisecondes. Le fichier audio se télécharge à part
/// (<c>GET /reactions/{id}/voice</c>), et se publie à part aussi : jamais dans un JSON.
/// </summary>
public sealed record VoiceReactionContent(int DurationMs) : ReactionContent;

/// <summary>Les règles d'un vocal, connues de l'app comme de l'API.</summary>
public static class VoiceRecordings
{
    /// <summary>AAC dans un fichier MP4 (<c>.m4a</c>).</summary>
    public const string ContentType = "audio/mp4";

    /// <summary>L'extension des fichiers de vocaux.</summary>
    public const string FileExtension = ".m4a";

    /// <summary>Un vocal dure 3 minutes au plus.</summary>
    public static readonly TimeSpan MaxDuration = TimeSpan.FromMinutes(3);

    /// <summary>5 Mo : trois minutes d'AAC à 64 kbit/s en font moins de 1,5.</summary>
    public const int MaxFileBytes = 5 * 1024 * 1024;
}

/// <summary>
/// Publier une réaction au chapitre indiqué dans l'adresse.
/// Sans visibilité, c'est celle choisie par défaut par l'auteur qui s'applique.
/// </summary>
public sealed record PostReactionRequest(ReactionContent Content, ReactionVisibility? Visibility = null);

public sealed record PostedReactionResponse(Guid Id);

/// <summary>
/// Une réaction, avec le chapitre où elle est placée et le nom de son auteur.
/// <see cref="IsUnheard"/> : un vocal d'ami que je n'ai pas encore écouté (sa pastille « nouveau »).
/// </summary>
public sealed record ReactionResponse(
    Guid Id,
    int Chapter,
    Guid AuthorId,
    string AuthorName,
    ReactionContent Content,
    ReactionVisibility Visibility,
    DateTimeOffset CreatedAt,
    bool IsUnheard = false);

/// <summary>
/// Une réaction d'un ami placée plus loin que le lecteur. En mode Repères, seuls le chapitre, l'auteur et
/// <see cref="IsVoice"/> sont connus : <see cref="Content"/> et <see cref="CreatedAt"/> sont null.
/// En mode Tout voir, ils sont remplis, et <see cref="IsUnheard"/> signale un vocal pas encore écouté.
/// </summary>
public sealed record UpcomingReactionResponse(
    Guid Id,
    int Chapter,
    string AuthorName,
    bool IsVoice,
    ReactionContent? Content,
    DateTimeOffset? CreatedAt,
    bool IsUnheard = false);
