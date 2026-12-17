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
/// <param name="Rating">Sa note (de 1 à 5), une fois le livre terminé et noté.</param>
public sealed record ReadingResponse(
    Guid BookId,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    ReadingMode Mode,
    int? Rating = null);

/// <summary>Une de mes lectures, avec le livre, ma progression, les amis qui lisent le même livre, et ma note.</summary>
public sealed record MyReadingResponse(
    Guid BookId,
    string Title,
    IReadOnlyList<string> Authors,
    string? CoverUrl,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    IReadOnlyList<string> FriendsReading,
    int? Rating = null);

/// <summary>Commencer un livre, ou l'ajouter comme déjà lu (il est alors terminé tout de suite, et peut être noté).</summary>
public sealed record StartReadingRequest(bool AlreadyRead = false);

/// <summary>Noter un livre terminé, de 1 à 5 étoiles (ou changer sa note).</summary>
public sealed record RateBookRequest(int Stars);

/// <summary>
/// Les notes d'un livre : la moyenne publique et anonyme (null tant qu'il y a moins de 3 notes), ma note,
/// et celles de mes amis. Les notes des autres lecteurs ne sont jamais données une à une.
/// </summary>
public sealed record BookRatingsResponse(int Count, double? Average, int? Mine, IReadOnlyList<FriendRatingResponse> Friends);

public sealed record FriendRatingResponse(string Name, int Stars);

/// <summary>Le lecteur vient de terminer ce chapitre (il peut en avoir terminé plusieurs d'un coup).</summary>
public sealed record FinishChapterRequest(int Chapter);

/// <summary>Changer le mode de lecture d'un livre, ou celui des prochains livres.</summary>
public sealed record ChangeReadingModeRequest(ReadingMode Mode);
