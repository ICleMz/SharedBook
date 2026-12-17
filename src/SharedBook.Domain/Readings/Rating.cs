using SharedBook.Domain.Common;

namespace SharedBook.Domain.Readings;

/// <summary>La note d'un lecteur pour un livre qu'il a terminé : de 1 à 5 étoiles.</summary>
public sealed record Rating
{
    public const int MinStars = 1;

    public const int MaxStars = 5;

    private Rating(int stars) => Stars = stars;

    public int Stars { get; }

    public static Rating Of(int stars) =>
        stars is >= MinStars and <= MaxStars
            ? new Rating(stars)
            : throw new DomainException($"Une note va de {MinStars} à {MaxStars} étoiles.");

    public override string ToString() => $"{Stars}/{MaxStars}";
}
