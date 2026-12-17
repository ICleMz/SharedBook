using SharedBook.Application.Common;
using SharedBook.Domain.Books;

namespace SharedBook.Application.Books;

/// <summary>
/// Un lecteur ajoute un livre à SharedBook, par l'ISBN de son édition : choisi dans une recherche, ou lu sur le code-barres.
/// </summary>
public sealed record AddBookCommand(Isbn Isbn);

/// <param name="IsNew">Le livre vient d'être créé ; sinon, il était déjà dans SharedBook (peut-être dans une autre édition).</param>
public sealed record AddedBook(BookDetails Book, bool IsNew);

/// <summary>
/// Un livre, c'est une œuvre : une nouvelle édition d'une œuvre déjà présente la rejoint, et ses lecteurs retrouvent
/// les mêmes réactions. Les informations du livre (titre, auteurs, résumé…) viennent toujours du catalogue, jamais
/// de l'app : personne ne peut glisser un faux titre dans SharedBook, que tous les lecteurs partagent.
/// </summary>
public sealed class AddBookHandler(IBookCatalog catalog, IBookRepository books, IUnitOfWork unitOfWork)
{
    public async Task<AddedBook> HandleAsync(AddBookCommand command, CancellationToken cancellationToken)
    {
        // Cette édition est déjà là ? Rien à faire.
        var existing = await books.FindByIsbnAsync(command.Isbn, cancellationToken);
        if (existing is not null)
        {
            return new AddedBook(BookDetails.From(existing), IsNew: false);
        }

        var found = await catalog.FindByIsbnAsync(command.Isbn, cancellationToken)
            ?? throw new NotFoundException($"Aucun catalogue ne connaît l'ISBN {command.Isbn}.");

        // Une autre édition de la même œuvre est déjà là : celle-ci la rejoint.
        if (found.WorkKey is { } workKey && await books.FindByWorkKeyAsync(workKey, cancellationToken) is { } sameWork)
        {
            sameWork.AddEdition(command.Isbn);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return new AddedBook(BookDetails.From(sameWork), IsNew: false);
        }

        var book = Book.Create(found.Title, found.Authors, command.Isbn, found.Summary, found.CoverUrl, found.WorkKey);
        books.Add(book);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AddedBook(BookDetails.From(book), IsNew: true);
    }
}
