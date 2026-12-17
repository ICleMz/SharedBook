using System.Globalization;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Voices;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Une lecture telle que la montre l'écran « Mes lectures ». <see cref="RatingStars"/> : ma note, si j'en ai donné une.</summary>
public sealed record ReadingCard(
    Guid BookId,
    string Title,
    string Authors,
    string Progress,
    string? FriendsReading,
    bool IsFinished,
    string CoverColor,
    string? RatingStars = null)
{
    public bool HasFriendsReading => FriendsReading is not null;

    public bool HasRating => RatingStars is not null;

    public static ReadingCard From(MyReadingResponse reading) =>
        new(
            reading.BookId,
            reading.Title,
            string.Join(", ", reading.Authors),
            reading.FinishedAt is null ? $"Chapitre {reading.CurrentChapter} en cours" : "Terminé",
            DescribeFriendsReading(reading.FriendsReading),
            reading.FinishedAt is not null,
            Covers.ColorFor(reading.Title),
            reading.Rating is { } stars ? Ratings.Stars(stars) : null);

    /// <summary>« Manon le lit aussi », « Manon et Chloé le lisent aussi »…</summary>
    public static string? DescribeFriendsReading(IReadOnlyList<string> names) => names.Count switch
    {
        0 => null,
        1 => $"{names[0]} le lit aussi",
        _ => $"{string.Join(", ", names.Take(names.Count - 1))} et {names[^1]} le lisent aussi",
    };
}

/// <summary>
/// Une réaction telle que la montrent les écrans du livre et du moment magique.
/// <see cref="ChapterLabel"/> n'est rempli que là où plusieurs chapitres se côtoient (« Chapitre 5 »).
/// <see cref="Voice"/> : le lecteur d'un vocal.
/// </summary>
public sealed record ReactionCard(
    Guid Id,
    string AuthorName,
    Emotion? Emotion,
    string? Text,
    string When,
    string? ChapterLabel = null,
    VoiceNote? Voice = null)
{
    public string Initial => AuthorName.Length > 0 ? AuthorName[..1].ToUpperInvariant() : "?";

    public bool HasEmotion => Emotion is not null;

    public bool HasText => Text is not null;

    public bool HasVoice => Voice is not null;

    public bool HasChapterLabel => ChapterLabel is not null;

    public static ReactionCard From(ReactionResponse reaction, DateTimeOffset now, VoicePlayer voices, bool showChapter = false) =>
        new(
            reaction.Id,
            reaction.AuthorName,
            (reaction.Content as EmotionReactionContent)?.Emotion,
            (reaction.Content as TextReactionContent)?.Text,
            DescribeWhen(reaction.CreatedAt, now),
            showChapter ? $"Chapitre {reaction.Chapter}" : null,
            VoiceFor(reaction.Id, reaction.Content, reaction.IsUnheard, voices));

    /// <summary>Une réaction à venir, en mode Tout voir : son contenu est connu, on la montre avec son chapitre.</summary>
    public static ReactionCard From(UpcomingReactionResponse reaction, DateTimeOffset now, VoicePlayer voices) =>
        new(
            reaction.Id,
            reaction.AuthorName,
            (reaction.Content as EmotionReactionContent)?.Emotion,
            (reaction.Content as TextReactionContent)?.Text,
            DescribeWhen(reaction.CreatedAt ?? now, now),
            $"Chapitre {reaction.Chapter}",
            VoiceFor(reaction.Id, reaction.Content, reaction.IsUnheard, voices));

    private static VoiceNote? VoiceFor(Guid reactionId, ReactionContent? content, bool isUnheard, VoicePlayer voices) =>
        content is VoiceReactionContent voice
            ? voices.Remote(reactionId, TimeSpan.FromMilliseconds(voice.DurationMs), isUnheard)
            : null;

    /// <summary>
    /// Quand l'ami a réagi, en mots : « il y a 3 jours », « en mars ».
    /// C'est ce qui rend la lecture asynchrone palpable : Manon a vécu ce chapitre des mois avant toi.
    /// </summary>
    public static string DescribeWhen(DateTimeOffset createdAt, DateTimeOffset now)
    {
        var days = (int)(now - createdAt).TotalDays;
        var french = CultureInfo.GetCultureInfo("fr-FR");

        return days switch
        {
            < 1 => "aujourd'hui",
            1 => "hier",
            < 7 => $"il y a {days} jours",
            < 14 => "il y a une semaine",
            < 30 => $"il y a {days / 7} semaines",
            _ when createdAt.Year == now.Year => $"en {createdAt.ToString("MMMM", french)}",
            _ => $"en {createdAt.ToString("MMMM yyyy", french)}",
        };
    }
}

/// <summary>Les émotions proposées, avec leur nom affiché.</summary>
public static class Emotions
{
    public static IReadOnlyList<Emotion> All { get; } = [Emotion.Love, Emotion.Laugh, Emotion.Shock, Emotion.Sadness, Emotion.Anger];

    public static string LabelFor(Emotion emotion) => emotion switch
    {
        Emotion.Love => "J'adore",
        Emotion.Laugh => "Drôle",
        Emotion.Shock => "Choc",
        Emotion.Sadness => "Triste",
        Emotion.Anger => "Colère",
        _ => emotion.ToString(),
    };
}

/// <summary>Tant que les livres n'ont pas de vraie couverture, chacun reçoit une couleur de reliure, toujours la même.</summary>
public static class Covers
{
    private static readonly string[] Palette = ["#2D4A7A", "#7A3324", "#1E5E57", "#8C6A2B", "#5B4A82", "#3E5C46"];

    public static string ColorFor(string title) =>
        Palette[title.Sum(character => character) % Palette.Length];
}
