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
public sealed record CatalogBookResponse(
    string Isbn,
    string Title,
    IReadOnlyList<string> Authors,
    string? Summary,
    string? CoverUrl,
    Guid? BookId);

/// <summary>Ajouter un livre par son ISBN, choisi dans une recherche ou lu sur le code-barres (avec ou sans tirets).</summary>
public sealed record AddBookRequest(string Isbn);
