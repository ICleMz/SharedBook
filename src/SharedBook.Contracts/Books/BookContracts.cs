namespace SharedBook.Contracts.Books;

/// <summary>Un livre de SharedBook : une œuvre, avec les ISBN de ses éditions connues (peut-être aucun).</summary>
public sealed record BookResponse(
    Guid Id,
    string Title,
    IReadOnlyList<string> Authors,
    IReadOnlyList<string> Isbns,
    string? Summary,
    string? CoverUrl);

/// <summary>
/// Une édition trouvée dans un catalogue public. Si son œuvre est déjà dans SharedBook (dans cette édition ou une autre),
/// <paramref name="BookId"/> le dit : l'app peut alors commencer la lecture directement, sans l'ajouter.
/// </summary>
/// <param name="RatingCount">Le nombre de notes du livre dans SharedBook (0 s'il n'y est pas).</param>
/// <param name="AverageRating">Leur moyenne, à une décimale, ou null tant qu'il y a moins de 3 notes.</param>
public sealed record CatalogBookResponse(
    string Isbn,
    string Title,
    IReadOnlyList<string> Authors,
    string? Summary,
    string? CoverUrl,
    Guid? BookId,
    int RatingCount = 0,
    double? AverageRating = null);

/// <summary>Ajouter un livre par son ISBN, choisi dans une recherche ou lu sur le code-barres (avec ou sans tirets).</summary>
public sealed record AddBookRequest(string Isbn);
