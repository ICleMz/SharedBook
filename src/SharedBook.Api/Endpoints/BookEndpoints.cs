using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Application.Books;
using SharedBook.Contracts.Books;
using SharedBook.Domain.Books;

namespace SharedBook.Api.Endpoints;

/// <summary>Le catalogue : chercher un livre, l'ajouter à SharedBook, consulter sa fiche.</summary>
internal static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        var books = app.MapGroup("/books").WithTags("Livres");

        books.MapGet("/search", SearchAsync);
        books.MapPost("", AddAsync);
        books.MapGet("/{bookId:guid}", GetAsync);

        return app;
    }

    private static async Task<Ok<List<CatalogBookResponse>>> SearchAsync(
        string? q,
        SearchCatalogHandler handler,
        CancellationToken cancellationToken)
    {
        var results = await handler.HandleAsync(new SearchCatalogQuery(q ?? string.Empty), cancellationToken);

        return TypedResults.Ok(results
            .Select(result => new CatalogBookResponse(
                result.Book.Isbn.Value,
                result.Book.Title,
                result.Book.Authors,
                result.Book.Summary,
                result.Book.CoverUrl?.ToString(),
                result.ExistingBookId?.Value,
                result.Ratings.Count,
                result.Ratings.Average))
            .ToList());
    }

    /// <summary>201 si le livre vient d'être ajouté, 200 s'il était déjà dans SharedBook : dans les deux cas, on le renvoie.</summary>
    private static async Task<Results<Created<BookResponse>, Ok<BookResponse>>> AddAsync(
        AddBookRequest request,
        AddBookHandler handler,
        CancellationToken cancellationToken)
    {
        // Isbn.Parse vérifie la clé de contrôle : un ISBN mal saisi donne une erreur 400, avec son explication.
        var added = await handler.HandleAsync(new AddBookCommand(Isbn.Parse(request.Isbn)), cancellationToken);
        var response = ToResponse(added.Book);

        return added.IsNew
            ? TypedResults.Created($"/books/{response.Id}", response)
            : TypedResults.Ok(response);
    }

    private static async Task<Ok<BookResponse>> GetAsync(
        Guid bookId,
        GetBookHandler handler,
        CancellationToken cancellationToken)
    {
        var book = await handler.HandleAsync(new GetBookQuery(new BookId(bookId)), cancellationToken);
        return TypedResults.Ok(ToResponse(book));
    }

    private static BookResponse ToResponse(BookDetails book) =>
        new(book.Id.Value, book.Title, book.Authors, [.. book.Isbns.Select(isbn => isbn.Value)], book.Summary, book.CoverUrl?.ToString());
}
