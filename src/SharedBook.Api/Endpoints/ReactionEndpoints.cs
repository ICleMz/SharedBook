using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Api.Mapping;
using SharedBook.Application.Reactions;
using SharedBook.Contracts.Reactions;
using SharedBook.Domain.Books;

namespace SharedBook.Api.Endpoints;

/// <summary>Les réactions placées à un chapitre d'un livre.</summary>
internal static class ReactionEndpoints
{
    public static IEndpointRouteBuilder MapReactionEndpoints(this IEndpointRouteBuilder app)
    {
        var reactions = app.MapGroup("/books/{bookId:guid}/chapters/{chapter:int}/reactions").WithTags("Réactions");

        reactions.MapPost("", PostAsync);
        reactions.MapGet("", ListAsync);

        app.MapGet("/books/{bookId:guid}/reactions", ListRangeAsync).WithTags("Réactions");

        return app;
    }

    private static async Task<Created<PostedReactionResponse>> PostAsync(
        Guid bookId,
        int chapter,
        PostReactionRequest request,
        ClaimsPrincipal user,
        PostReactionHandler handler,
        CancellationToken cancellationToken)
    {
        var reactionId = await handler.HandleAsync(
            new PostReactionCommand(
                user.GetUserId(),
                new BookId(bookId),
                chapter,
                request.Content.ToDomain(),
                request.Visibility?.ToDomain()),
            cancellationToken);

        // Pas d'adresse propre à une réaction pour l'instant : on la retrouve dans la liste de son chapitre.
        return TypedResults.Created((string?)null, new PostedReactionResponse(reactionId.Value));
    }

    /// <summary>Seulement les réactions que l'utilisateur a le droit de voir, de la plus ancienne à la plus récente.</summary>
    private static async Task<Ok<List<ReactionResponse>>> ListAsync(
        Guid bookId,
        int chapter,
        ClaimsPrincipal user,
        GetChapterReactionsHandler handler,
        CancellationToken cancellationToken)
    {
        var reactions = await handler.HandleAsync(
            new GetChapterReactionsQuery(user.GetUserId(), new BookId(bookId), chapter),
            cancellationToken);

        return TypedResults.Ok(reactions.Select(reaction => reaction.ToResponse()).ToList());
    }

    /// <summary>
    /// Les réactions visibles de plusieurs chapitres à la suite (<c>?fromChapter=2&amp;toChapter=15</c>),
    /// par chapitre puis de la plus ancienne à la plus récente : tout ce qu'une longue session de lecture a débloqué.
    /// </summary>
    private static async Task<Ok<List<ReactionResponse>>> ListRangeAsync(
        Guid bookId,
        int fromChapter,
        int toChapter,
        ClaimsPrincipal user,
        GetChapterReactionsHandler handler,
        CancellationToken cancellationToken)
    {
        var reactions = await handler.HandleAsync(
            new GetChapterReactionsQuery(user.GetUserId(), new BookId(bookId), fromChapter, toChapter),
            cancellationToken);

        return TypedResults.Ok(reactions.Select(reaction => reaction.ToResponse()).ToList());
    }
}
