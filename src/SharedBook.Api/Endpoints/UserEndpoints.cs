using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Api.Mapping;
using SharedBook.Application.Users;
using SharedBook.Contracts.Readings;
using SharedBook.Contracts.Users;

namespace SharedBook.Api.Endpoints;

internal static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // Pas besoin de RequireAuthorization : toutes les routes exigent déjà une connexion (voir Program.cs).
        var me = app.MapGroup("/me").WithTags("Utilisateur");

        me.MapGet("", GetCurrentUserAsync);
        me.MapPut("/reading-mode", ChangeDefaultReadingModeAsync);

        return app;
    }

    private static async Task<Ok<CurrentUserResponse>> GetCurrentUserAsync(
        ClaimsPrincipal user,
        GetCurrentUserHandler handler,
        CancellationToken cancellationToken)
    {
        var currentUser = await handler.HandleAsync(new GetCurrentUserQuery(user.GetUserId()), cancellationToken);
        return TypedResults.Ok(new CurrentUserResponse(
            currentUser.Id.Value,
            currentUser.DisplayName,
            currentUser.FriendCode.Value,
            currentUser.DefaultReadingMode.ToContract()));
    }

    /// <summary>Le mode de lecture de mes prochains livres. Ceux déjà commencés gardent le leur.</summary>
    private static async Task<NoContent> ChangeDefaultReadingModeAsync(
        ChangeReadingModeRequest request,
        ClaimsPrincipal user,
        ChangeDefaultReadingModeHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(
            new ChangeDefaultReadingModeCommand(user.GetUserId(), request.Mode.ToDomain()),
            cancellationToken);
        return TypedResults.NoContent();
    }
}
