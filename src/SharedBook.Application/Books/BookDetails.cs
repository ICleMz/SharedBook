using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>Un livre de SharedBook, tel qu'on le montre.</summary>
public sealed record BookDetails(
    BookId Id,
    string Title,
    IReadOnlyList<string> Authors,
    Isbn? Isbn,
    string? Summary,
    Uri? CoverUrl)
{
    internal static BookDetails From(Book book) =>
        new(book.Id, book.Title, book.Authors, book.Isbn, book.Summary, book.CoverUrl);
}
