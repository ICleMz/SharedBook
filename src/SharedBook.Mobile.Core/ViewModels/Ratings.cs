using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Une des cinq étoiles qu'on touche pour noter un livre.</summary>
public sealed partial class StarOption(int value) : ObservableObject
{
    public int Value { get; } = value;

    [ObservableProperty]
    public partial bool IsFilled { get; set; }
}

/// <summary>La note d'un ami, telle qu'on la montre : « Manon », « ★★★★★ ».</summary>
public sealed record FriendRatingItem(string Name, string Stars);

/// <summary>Comment on montre les notes : en étoiles, et la moyenne en mots.</summary>
public static class Ratings
{
    public const int MaxStars = 5;

    private static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");

    /// <summary>« ★★★★☆ » pour 4 étoiles sur 5.</summary>
    public static string Stars(int stars) =>
        new string('★', Math.Clamp(stars, 0, MaxStars)) + new string('☆', MaxStars - Math.Clamp(stars, 0, MaxStars));

    /// <summary>
    /// « 4,3 ★ · 37 notes ». Sous trois notes, l'API ne donne pas de moyenne : on dit seulement combien il y en a.
    /// Sans aucune note : rien.
    /// </summary>
    public static string? DescribeAverage(int count, double? average) => (count, average) switch
    {
        (0, _) => null,
        (_, null) => count == 1 ? "1 note, pas encore de moyenne" : $"{count} notes, pas encore de moyenne",
        (_, { } value) => $"{value.ToString("0.0", French)} ★ · {count} notes",
    };

    public static IReadOnlyList<StarOption> CreateOptions() =>
        [.. Enumerable.Range(1, MaxStars).Select(value => new StarOption(value))];

    public static void Fill(IEnumerable<StarOption> options, int? stars)
    {
        foreach (var option in options)
        {
            option.IsFilled = stars is { } value && option.Value <= value;
        }
    }
}
