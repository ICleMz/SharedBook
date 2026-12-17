namespace SharedBook.Contracts.Readings;

/// <summary>Où en est le lecteur dans un livre.</summary>
/// <param name="LastFinishedChapter">Le dernier chapitre terminé, ou 0 si aucun.</param>
/// <param name="CurrentChapter">Le chapitre en cours de lecture.</param>
/// <param name="FinishedAt">La date de fin du livre, ou null s'il est en cours.</param>
public sealed record ReadingResponse(
    Guid BookId,
    int LastFinishedChapter,
    int CurrentChapter,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt);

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
