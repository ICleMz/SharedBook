using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Application.Friendships;
using SharedBook.Contracts.Friends;
using SharedBook.Domain.Users;

namespace SharedBook.Api.Endpoints;

/// <summary>
/// Les amis de l'utilisateur connecté. On désigne toujours « l'autre » par son identifiant d'utilisateur :
/// l'app n'a pas à connaître la mécanique des demandes.
/// </summary>
internal static class FriendEndpoints
{
    public static IEndpointRouteBuilder MapFriendEndpoints(this IEndpointRouteBuilder app)
    {
        var friends = app.MapGroup("/friends").WithTags("Amis");

        friends.MapGet("", ListAsync);
        friends.MapPost("/requests", SendRequestAsync);
        friends.MapPost("/requests/{requesterId:guid}/accept", AcceptAsync);
        // Refuser une demande, annuler la sienne ou retirer un ami : dans tous les cas, on supprime le lien.
        friends.MapDelete("/{userId:guid}", RemoveAsync);

        return app;
    }

    private static async Task<Ok<FriendsResponse>> ListAsync(
        ClaimsPrincipal user,
        GetFriendsHandler handler,
        CancellationToken cancellationToken)
    {
        var overview = await handler.HandleAsync(new GetFriendsQuery(user.GetUserId()), cancellationToken);

        return TypedResults.Ok(new FriendsResponse(
            [.. overview.Friends.Select(ToResponse)],
            [.. overview.IncomingRequests.Select(ToResponse)],
            [.. overview.OutgoingRequests.Select(ToResponse)]));
    }

    /// <summary>201 si la demande attend une réponse, 200 si elle a accepté celle que l'autre avait déjà envoyée.</summary>
    private static async Task<Results<Created<SentFriendRequestResponse>, Ok<SentFriendRequestResponse>>> SendRequestAsync(
        SendFriendRequestRequest request,
        ClaimsPrincipal user,
        SendFriendRequestHandler handler,
        CancellationToken cancellationToken)
    {
        // FriendCode.Parse accepte le code tel qu'on le tape ; un code mal formé donne une erreur 400.
        var sent = await handler.HandleAsync(
            new SendFriendRequestCommand(user.GetUserId(), FriendCode.Parse(request.FriendCode)),
            cancellationToken);
        var response = new SentFriendRequestResponse(sent.UserId.Value, sent.DisplayName, sent.AreNowFriends);

        return sent.AreNowFriends
            ? TypedResults.Ok(response)
            : TypedResults.Created("/friends", response);
    }

    private static async Task<NoContent> AcceptAsync(
        Guid requesterId,
        ClaimsPrincipal user,
        AcceptFriendRequestHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new AcceptFriendRequestCommand(user.GetUserId(), new UserId(requesterId)), cancellationToken);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> RemoveAsync(
        Guid userId,
        ClaimsPrincipal user,
        RemoveFriendHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new RemoveFriendCommand(user.GetUserId(), new UserId(userId)), cancellationToken);
        return TypedResults.NoContent();
    }

    private static FriendResponse ToResponse(FriendSummary friend) =>
        new(friend.UserId.Value, friend.DisplayName, friend.Since);
}
