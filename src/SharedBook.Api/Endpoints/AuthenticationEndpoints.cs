using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Application.Accounts;
using SharedBook.Contracts.Authentication;
using SharedBook.Domain.Accounts;

namespace SharedBook.Api.Endpoints;

/// <summary>
/// Les points d'entrée de la connexion. Ils sont ouverts à tous (on n'est pas encore connecté),
/// mais chacun exige une preuve : un jeton Google ou Apple, ou un jeton de rafraîchissement.
/// </summary>
internal static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/auth")
            .AllowAnonymous()
            .WithTags("Connexion");

        auth.MapPost("/google", SignInWithGoogleAsync);
        auth.MapPost("/apple", SignInWithAppleAsync);
        auth.MapPost("/refresh", RefreshAsync);
        auth.MapPost("/sign-out", SignOutAsync);

        // La connexion par simple nom n'existe que sur le PC du développeur : en production, cette route n'existe pas.
        if (app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
        {
            auth.MapPost("/dev", SignInForDevelopmentAsync);
        }

        return app;
    }

    private static async Task<Ok<AuthTokensResponse>> SignInForDevelopmentAsync(
        DevelopmentSignInRequest request,
        SignInHandler handler,
        CancellationToken cancellationToken)
    {
        var tokens = await handler.HandleAsync(
            new SignInCommand(LoginProvider.Development, request.DisplayName),
            cancellationToken);
        return TypedResults.Ok(ToResponse(tokens));
    }

    // Les gestionnaires (SignInHandler…) sont fournis par l'injection de dépendances, comme le jeton d'annulation
    // (annulé si l'app coupe la connexion). L'endpoint traduit le HTTP en commande, puis le résultat en réponse.
    private static async Task<Ok<AuthTokensResponse>> SignInWithGoogleAsync(
        SignInWithGoogleRequest request,
        SignInHandler handler,
        CancellationToken cancellationToken)
    {
        var tokens = await handler.HandleAsync(new SignInCommand(LoginProvider.Google, request.IdToken), cancellationToken);
        return TypedResults.Ok(ToResponse(tokens));
    }

    private static async Task<Ok<AuthTokensResponse>> SignInWithAppleAsync(
        SignInWithAppleRequest request,
        SignInHandler handler,
        CancellationToken cancellationToken)
    {
        var tokens = await handler.HandleAsync(
            new SignInCommand(LoginProvider.Apple, request.IdToken, request.DisplayName),
            cancellationToken);
        return TypedResults.Ok(ToResponse(tokens));
    }

    private static async Task<Ok<AuthTokensResponse>> RefreshAsync(
        RefreshSessionRequest request,
        RefreshSessionHandler handler,
        CancellationToken cancellationToken)
    {
        var tokens = await handler.HandleAsync(new RefreshSessionCommand(request.RefreshToken), cancellationToken);
        return TypedResults.Ok(ToResponse(tokens));
    }

    private static async Task<NoContent> SignOutAsync(
        SignOutRequest request,
        SignOutHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new SignOutCommand(request.RefreshToken), cancellationToken);
        return TypedResults.NoContent();
    }

    private static AuthTokensResponse ToResponse(AuthTokens tokens) =>
        new(tokens.AccessToken, tokens.AccessTokenExpiresAt, tokens.RefreshToken, tokens.RefreshTokenExpiresAt);
}
