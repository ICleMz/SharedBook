using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>Un livre de SharedBook, tel qu'on le montre, avec les ISBN de ses éditions connues.</summary>
public sealed record BookDetails(
    BookId Id,
    string Title,
    IReadOnlyList<string> Authors,
    IReadOnlyList<Isbn> Isbns,
    string? Summary,
    Uri? CoverUrl)
{
    internal static BookDetails From(Book book) =>
        new(book.Id, book.Title, book.Authors, [.. book.Editions.Select(edition => edition.Isbn)], book.Summary, book.CoverUrl);
}
