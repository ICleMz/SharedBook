namespace SharedBook.Domain.Books;

/// <summary>Identifiant d'un livre.</summary>
public readonly record struct BookId(Guid Value)
{
    public static BookId New() => new(Guid.CreateVersion7());
}
