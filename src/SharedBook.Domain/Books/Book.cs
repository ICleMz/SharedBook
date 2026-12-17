using SharedBook.Domain.Common;

namespace SharedBook.Domain.Books;

/// <summary>
/// Un livre de SharedBook : une œuvre, pas une édition. <i>L'Étranger</i> en poche ou en grand format, c'est le même livre,
/// et tous ses lecteurs partagent les mêmes réactions. Ses informations viennent d'une base publique
/// (Google Books, Open Library) et sont enregistrées la première fois qu'un lecteur l'ajoute.
/// </summary>
public sealed class Book
{
    public const int TitleMaxLength = 500;

    private readonly List<Edition> _editions = [];

    private Book(BookId id, string title, IReadOnlyList<string> authors, WorkKey? workKey, string? summary, Uri? coverUrl)
    {
        Id = id;
        Title = title;
        Authors = authors;
        WorkKey = workKey;
        Summary = summary;
        CoverUrl = coverUrl;
    }

    public BookId Id { get; }

    public string Title { get; }

    /// <summary>Les auteurs, éventuellement aucun si la base publique ne les connaît pas.</summary>
    public IReadOnlyList<string> Authors { get; }

    /// <summary>
    /// L'identifiant de l'œuvre dans les catalogues publics, s'il est connu. Une nouvelle édition qui porte le même
    /// rejoint ce livre au lieu d'en créer un autre.
    /// </summary>
    public WorkKey? WorkKey { get; }

    /// <summary>Les éditions ajoutées par les lecteurs, chacune avec son ISBN. Un livre peut n'en avoir aucune.</summary>
    public IReadOnlyCollection<Edition> Editions => _editions.AsReadOnly();

    public string? Summary { get; }

    public Uri? CoverUrl { get; }

    public static Book Create(
        string title,
        IEnumerable<string> authors,
        Isbn? isbn = null,
        string? summary = null,
        Uri? coverUrl = null,
        WorkKey? workKey = null)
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

        var book = new Book(BookId.New(), title.Trim(), cleanAuthors, workKey, cleanSummary, coverUrl);
        if (isbn is not null)
        {
            book.AddEdition(isbn);
        }

        return book;
    }

    public bool HasEdition(Isbn isbn) => _editions.Any(edition => edition.Isbn == isbn);

    /// <summary>Une édition de plus pour ce livre. Ajouter deux fois la même ne change rien.</summary>
    public void AddEdition(Isbn isbn)
    {
        ArgumentNullException.ThrowIfNull(isbn);

        if (!HasEdition(isbn))
        {
            _editions.Add(new Edition(isbn));
        }
    }
}
