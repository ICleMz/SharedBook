using SharedBook.Application.Common;
using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>Un lecteur consulte la fiche d'un livre de SharedBook.</summary>
public sealed record GetBookQuery(BookId BookId);

public sealed class GetBookHandler(IBookRepository books)
{
    public async Task<BookDetails> HandleAsync(GetBookQuery query, CancellationToken cancellationToken)
    {
        var book = await books.FindAsync(query.BookId, cancellationToken)
            ?? throw new NotFoundException("Ce livre n'existe pas.");

        return BookDetails.From(book);
    }
}
