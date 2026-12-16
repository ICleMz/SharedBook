namespace SharedBook.Contracts.Books;

/// <summary>Un livre de SharedBook.</summary>
public sealed record BookResponse(
    Guid Id,
    string Title,
    IReadOnlyList<string> Authors,
    string? Isbn,
    string? Summary,
    string? CoverUrl);

/// <summary>
/// Un livre trouvé dans un catalogue public. S'il est déjà dans SharedBook, <paramref name="BookId"/> le dit :
/// l'app peut alors commencer la lecture directement, sans l'ajouter.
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
