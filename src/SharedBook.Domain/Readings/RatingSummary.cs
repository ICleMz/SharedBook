namespace SharedBook.Domain.Readings;

/// <summary>
/// La moyenne publique des notes d'un livre : anonyme, arrondie à une décimale, et seulement à partir de
/// <see cref="MinimumCount"/> notes. Avec une seule note, la « moyenne » n'apprendrait rien, et révélerait
/// la note d'une personne facile à deviner.
/// </summary>
/// <param name="Count">Le nombre de notes, toujours connu.</param>
/// <param name="Average">La moyenne, ou null tant qu'il n'y a pas assez de notes.</param>
public sealed record RatingSummary(int Count, double? Average)
{
    public const int MinimumCount = 3;

    public static RatingSummary None { get; } = new(0, null);

    public static RatingSummary From(int count, int totalStars) =>
        count < MinimumCount
            ? new RatingSummary(count, null)
            : new RatingSummary(count, Math.Round((double)totalStars / count, 1, MidpointRounding.AwayFromZero));

    public static RatingSummary From(IReadOnlyCollection<Rating> ratings) =>
        From(ratings.Count, ratings.Sum(rating => rating.Stars));
}
