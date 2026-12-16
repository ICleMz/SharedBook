using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Application.Users;
using SharedBook.Contracts.Users;

namespace SharedBook.Api.Endpoints;

internal static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(this IEndpointRouteBuilder app)
    {
        // Pas besoin de RequireAuthorization : toutes les routes exigent déjà une connexion (voir Program.cs).
        app.MapGet("/me", GetCurrentUserAsync).WithTags("Utilisateur");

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
            currentUser.FriendCode.Value));
    }
}
