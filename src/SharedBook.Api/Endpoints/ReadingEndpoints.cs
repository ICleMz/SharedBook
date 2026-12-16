using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Application.Readings;
using SharedBook.Contracts.Readings;
using SharedBook.Domain.Books;

namespace SharedBook.Api.Endpoints;

/// <summary>La lecture d'un livre par l'utilisateur connecté : une seule par livre, d'où « reading » au singulier.</summary>
internal static class ReadingEndpoints
{
    public static IEndpointRouteBuilder MapReadingEndpoints(this IEndpointRouteBuilder app)
    {
        var reading = app.MapGroup("/books/{bookId:guid}/reading").WithTags("Lectures");

        reading.MapPost("", StartAsync);
        reading.MapGet("", GetAsync);
        reading.MapPost("/finished-chapters", FinishChapterAsync);
        reading.MapPost("/finish", FinishBookAsync);

        return app;
    }

    private static async Task<Created> StartAsync(
        Guid bookId,
        ClaimsPrincipal user,
        StartReadingHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new StartReadingCommand(user.GetUserId(), new BookId(bookId)), cancellationToken);
        return TypedResults.Created($"/books/{bookId}/reading");
    }

    private static async Task<Ok<ReadingResponse>> GetAsync(
        Guid bookId,
        ClaimsPrincipal user,
        GetReadingHandler handler,
        CancellationToken cancellationToken)
    {
        var progress = await handler.HandleAsync(new GetReadingQuery(user.GetUserId(), new BookId(bookId)), cancellationToken);

        return TypedResults.Ok(new ReadingResponse(
            progress.BookId.Value,
            progress.LastFinishedChapter,
            progress.CurrentChapter,
            progress.StartedAt,
            progress.FinishedAt));
    }

    private static async Task<NoContent> FinishChapterAsync(
        Guid bookId,
        FinishChapterRequest request,
        ClaimsPrincipal user,
        FinishChapterHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(
            new FinishChapterCommand(user.GetUserId(), new BookId(bookId), request.Chapter),
            cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> FinishBookAsync(
        Guid bookId,
        ClaimsPrincipal user,
        FinishBookHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new FinishBookCommand(user.GetUserId(), new BookId(bookId)), cancellationToken);
        return TypedResults.NoContent();
    }
}
