using System.Text.Json.Serialization;

namespace SharedBook.Contracts.Readings;

/// <summary>Ce que le lecteur voit, à l'avance, des réactions placées plus loin que lui.</summary>
[JsonConverter(typeof(CamelCaseEnumConverter<ReadingMode>))]
public enum ReadingMode
{
    /// <summary>Rien : on découvre les réactions en terminant leur chapitre.</summary>
    Surprise,

    /// <summary>Où sont les réactions (chapitre, ami, vocal ou non), sans leur contenu. Le mode par défaut.</summary>
    Landmarks,

    /// <summary>Tout, contenu compris.</summary>
    Everything,
}

/// <summary>Où en est le lecteur dans un livre.</summary>
/// <param name="LastFinishedChapter">Le dernier chapitre terminé, ou 0 si aucun.</param>
/// <param name="CurrentChapter">Le chapitre en cours de lecture.</param>
/// <param name="FinishedAt">La date de fin du livre, ou null s'il est en cours.</param>
/// <param name="Mode">Ce qu'il voit, à l'avance, des réactions placées plus loin.</param>
public sealed record ReadingResponse(
    Guid BookId,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    ReadingMode Mode);

/// <summary>Une de mes lectures, avec le livre, ma progression, et les amis qui lisent le même livre.</summary>
public sealed record MyReadingResponse(
    Guid BookId,
    string Title,
    IReadOnlyList<string> Authors,
    string? CoverUrl,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    IReadOnlyList<string> FriendsReading);

/// <summary>Le lecteur vient de terminer ce chapitre (il peut en avoir terminé plusieurs d'un coup).</summary>
public sealed record FinishChapterRequest(int Chapter);

/// <summary>Changer le mode de lecture d'un livre, ou celui des prochains livres.</summary>
public sealed record ChangeReadingModeRequest(ReadingMode Mode);
