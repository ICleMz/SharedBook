using SharedBook.Application.Common;
using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>
/// Un lecteur ajoute un livre à SharedBook, par son ISBN : choisi dans une recherche, ou lu sur le code-barres.
/// </summary>
public sealed record AddBookCommand(Isbn Isbn);

/// <param name="IsNew">Le livre vient d'être créé ; sinon, il était déjà dans SharedBook.</param>
public sealed record AddedBook(BookDetails Book, bool IsNew);

/// <summary>
/// Les informations du livre (titre, auteurs, résumé…) viennent toujours du catalogue, jamais de l'app :
/// personne ne peut glisser un faux titre dans SharedBook, que tous les lecteurs partagent.
/// </summary>
public sealed class AddBookHandler(IBookCatalog catalog, IBookRepository books, IUnitOfWork unitOfWork)
{
    public async Task<AddedBook> HandleAsync(AddBookCommand command, CancellationToken cancellationToken)
    {
        // Déjà ajouté par quelqu'un ? Tous ses lecteurs se retrouvent sur le même livre, et donc sur les mêmes réactions.
        var existing = await books.FindByIsbnAsync(command.Isbn, cancellationToken);
        if (existing is not null)
        {
            return new AddedBook(BookDetails.From(existing), IsNew: false);
        }

        var found = await catalog.FindByIsbnAsync(command.Isbn, cancellationToken)
            ?? throw new NotFoundException($"Aucun catalogue ne connaît l'ISBN {command.Isbn}.");

        var book = Book.Create(found.Title, found.Authors, command.Isbn, found.Summary, found.CoverUrl);
        books.Add(book);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AddedBook(BookDetails.From(book), IsNew: true);
    }
}
