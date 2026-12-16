using SharedBook.Domain.Common;

namespace SharedBook.Domain.Books;

/// <summary>
/// Un livre du catalogue. Ses informations viennent d'une base publique (Google Books, Open Library)
/// et sont enregistrées chez nous la première fois qu'un utilisateur l'ajoute.
/// </summary>
public sealed class Book
{
    public const int TitleMaxLength = 500;

    private Book(BookId id, string title, IReadOnlyList<string> authors, Isbn? isbn, string? summary, Uri? coverUrl)
    {
        Id = id;
        Title = title;
        Authors = authors;
        Isbn = isbn;
        Summary = summary;
        CoverUrl = coverUrl;
    }

    public BookId Id { get; }

    public string Title { get; }

    /// <summary>Les auteurs, éventuellement aucun si la base publique ne les connaît pas.</summary>
    public IReadOnlyList<string> Authors { get; }

    /// <summary>L'ISBN, s'il est connu : certaines éditions n'en ont pas dans les bases publiques.</summary>
    public Isbn? Isbn { get; }

    public string? Summary { get; }

    public Uri? CoverUrl { get; }

    public static Book Create(
        string title,
        IEnumerable<string> authors,
        Isbn? isbn = null,
        string? summary = null,
        Uri? coverUrl = null)
    {
        ArgumentNullException.ThrowIfNull(authors);

        if (string.IsNullOrWhiteSpace(title))
        {
            throw new DomainException("Un livre doit avoir un titre.");
        }

        if (title.Trim().Length > TitleMaxLength)
        {
            throw new DomainException($"Le titre d'un livre ne peut pas dépasser {TitleMaxLength} caractères.");
        }

        var cleanAuthors = authors
            .Where(author => !string.IsNullOrWhiteSpace(author))
            .Select(author => author.Trim())
            .Distinct()
            .ToList()
            .AsReadOnly();

        var cleanSummary = string.IsNullOrWhiteSpace(summary) ? null : summary.Trim();

        return new Book(BookId.New(), title.Trim(), cleanAuthors, isbn, cleanSummary, coverUrl);
    }
}
