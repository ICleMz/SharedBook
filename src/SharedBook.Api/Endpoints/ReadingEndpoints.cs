using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Api.Mapping;
using SharedBook.Application.Reactions;
using SharedBook.Application.Readings;
using SharedBook.Contracts.Reactions;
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
        reading.MapPut("/mode", ChangeModeAsync);
        reading.MapGet("/upcoming-reactions", ListUpcomingReactionsAsync);
        reading.MapPut("/rating", RateAsync);

        app.MapGet("/readings", ListMineAsync).WithTags("Lectures");
        app.MapGet("/books/{bookId:guid}/ratings", GetRatingsAsync).WithTags("Notes");

        return app;
    }

    /// <summary>Mes lectures, celles en cours d'abord : l'écran d'accueil de l'app.</summary>
    private static async Task<Ok<List<MyReadingResponse>>> ListMineAsync(
        ClaimsPrincipal user,
        GetMyReadingsHandler handler,
        CancellationToken cancellationToken)
    {
        var readings = await handler.HandleAsync(new GetMyReadingsQuery(user.GetUserId()), cancellationToken);

        return TypedResults.Ok(readings
            .Select(reading => new MyReadingResponse(
                reading.Book.Id.Value,
                reading.Book.Title,
                reading.Book.Authors,
                reading.Book.CoverUrl?.ToString(),
                reading.LastFinishedChapter,
                reading.CurrentChapter,
                reading.StartedAt,
                reading.FinishedAt,
                reading.FriendsReading,
                reading.Rating?.Stars))
            .ToList());
    }

    /// <summary>Commencer un livre. Avec <c>{ "alreadyRead": true }</c>, il est ajouté comme déjà lu. Sans corps : commencé.</summary>
    private static async Task<Created> StartAsync(
        Guid bookId,
        StartReadingRequest? request,
        ClaimsPrincipal user,
        StartReadingHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(
            new StartReadingCommand(user.GetUserId(), new BookId(bookId), request?.AlreadyRead ?? false),
            cancellationToken);
        return TypedResults.Created($"/books/{bookId}/reading");
    }

    /// <summary>Noter un livre terminé (ou changer sa note) : 400 si le livre n'est pas terminé ou la note hors de 1 à 5.</summary>
    private static async Task<NoContent> RateAsync(
        Guid bookId,
        RateBookRequest request,
        ClaimsPrincipal user,
        RateBookHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new RateBookCommand(user.GetUserId(), new BookId(bookId), request.Stars), cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>La moyenne publique et anonyme, ma note, et celles de mes amis.</summary>
    private static async Task<Ok<BookRatingsResponse>> GetRatingsAsync(
        Guid bookId,
        ClaimsPrincipal user,
        GetBookRatingsHandler handler,
        CancellationToken cancellationToken)
    {
        var ratings = await handler.HandleAsync(new GetBookRatingsQuery(user.GetUserId(), new BookId(bookId)), cancellationToken);

        return TypedResults.Ok(new BookRatingsResponse(
            ratings.Summary.Count,
            ratings.Summary.Average,
            ratings.Mine?.Stars,
            [.. ratings.Friends.Select(friend => new FriendRatingResponse(friend.Name, friend.Rating.Stars))]));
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
            progress.FinishedAt,
            progress.Mode.ToContract(),
            progress.Rating?.Stars));
    }

    private static async Task<NoContent> ChangeModeAsync(
        Guid bookId,
        ChangeReadingModeRequest request,
        ClaimsPrincipal user,
        ChangeReadingModeHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(
            new ChangeReadingModeCommand(user.GetUserId(), new BookId(bookId), request.Mode.ToDomain()),
            cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// Les réactions de mes amis placées plus loin que moi, selon mon mode de lecture :
    /// rien en mode Surprise, des repères sans contenu en mode Repères, tout en mode Tout voir.
    /// Ce que le mode cache n'est jamais envoyé : le filtre est fait ici, pas dans l'app.
    /// </summary>
    private static async Task<Ok<List<UpcomingReactionResponse>>> ListUpcomingReactionsAsync(
        Guid bookId,
        ClaimsPrincipal user,
        GetUpcomingReactionsHandler handler,
        CancellationToken cancellationToken)
    {
        var reactions = await handler.HandleAsync(
            new GetUpcomingReactionsQuery(user.GetUserId(), new BookId(bookId)),
            cancellationToken);

        return TypedResults.Ok(reactions.Select(reaction => reaction.ToResponse()).ToList());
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
