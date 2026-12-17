using CommunityToolkit.Mvvm.ComponentModel;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Un mode de lecture proposé au choix, avec son nom et ce qu'il change.</summary>
public sealed partial class ReadingModeOption(ReadingMode mode) : ObservableObject
{
    public ReadingMode Mode { get; } = mode;

    public string Label { get; } = ReadingModes.LabelFor(mode);

    public string Description { get; } = ReadingModes.DescriptionFor(mode);

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>Un chapitre plus loin dans le livre où des amis ont réagi : « Chapitre 9 », « Manon (vocal), Chloé ».</summary>
public sealed record LandmarkItem(string Chapter, string Who);

/// <summary>Les modes de lecture, et la façon d'annoncer ce qui attend le lecteur.</summary>
public static class ReadingModes
{
    public static IReadOnlyList<ReadingMode> All { get; } = [ReadingMode.Surprise, ReadingMode.Landmarks, ReadingMode.Everything];

    public static string LabelFor(ReadingMode mode) => mode switch
    {
        ReadingMode.Surprise => "Surprise",
        ReadingMode.Landmarks => "Repères",
        ReadingMode.Everything => "Tout voir",
        _ => mode.ToString(),
    };

    public static string DescriptionFor(ReadingMode mode) => mode switch
    {
        ReadingMode.Surprise => "Rien à l'avance : tu découvres les réactions en terminant leur chapitre.",
        ReadingMode.Landmarks => "Tu sais où tes amis ont réagi, sans savoir ce qu'ils ont dit.",
        ReadingMode.Everything => "Tu vois aussi les réactions des chapitres que tu n'as pas encore lus.",
        _ => string.Empty,
    };

    public static IReadOnlyList<ReadingModeOption> CreateOptions(ReadingMode selected)
    {
        var options = All.Select(mode => new ReadingModeOption(mode)).ToList();
        Select(options, selected);
        return options;
    }

    public static void Select(IEnumerable<ReadingModeOption> options, ReadingMode selected)
    {
        foreach (var option in options)
        {
            option.IsSelected = option.Mode == selected;
        }
    }

    /// <summary>
    /// Le prochain arrêt : le premier chapitre où un ami a réagi, et qui y a réagi.
    /// « Fin du chapitre 5 : Manon y a laissé un vocal. » Un vocal passe devant : c'est pour lui qu'on s'arrête.
    /// </summary>
    public static string? DescribeNextStop(IReadOnlyList<UpcomingReactionResponse> upcoming)
    {
        if (upcoming.Count == 0)
        {
            return null;
        }

        var chapter = upcoming.Min(reaction => reaction.Chapter);
        var atChapter = upcoming.Where(reaction => reaction.Chapter == chapter).ToList();
        var voiceAuthors = Names(atChapter.Where(reaction => reaction.IsVoice));

        var names = voiceAuthors.Count > 0 ? voiceAuthors : Names(atChapter);
        var what = voiceAuthors.Count > 0 ? "laissé un vocal" : "réagi";
        return $"Fin du chapitre {chapter} : {JoinNames(names)} y {(names.Count == 1 ? "a" : "ont")} {what}.";
    }

    /// <summary>Les chapitres suivants où des amis ont réagi, un par ligne, après le prochain arrêt.</summary>
    public static IReadOnlyList<LandmarkItem> DescribeLaterLandmarks(IReadOnlyList<UpcomingReactionResponse> upcoming)
    {
        if (upcoming.Count == 0)
        {
            return [];
        }

        var nextStop = upcoming.Min(reaction => reaction.Chapter);

        return
        [
            .. upcoming
                .Where(reaction => reaction.Chapter > nextStop)
                .GroupBy(reaction => reaction.Chapter)
                .OrderBy(group => group.Key)
                .Select(group => new LandmarkItem(
                    $"Chapitre {group.Key}",
                    string.Join(", ", group
                        .GroupBy(reaction => reaction.AuthorName)
                        .Select(byAuthor => byAuthor.Any(reaction => reaction.IsVoice) ? $"{byAuthor.Key} (vocal)" : byAuthor.Key)))),
        ];
    }

    private static List<string> Names(IEnumerable<UpcomingReactionResponse> reactions) =>
        [.. reactions.Select(reaction => reaction.AuthorName).Distinct()];

    private static string JoinNames(IReadOnlyList<string> names) =>
        names.Count == 1 ? names[0] : $"{string.Join(", ", names.Take(names.Count - 1))} et {names[^1]}";
}
