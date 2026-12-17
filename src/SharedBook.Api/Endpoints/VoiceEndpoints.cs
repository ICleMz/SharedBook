using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using SharedBook.Api.Authentication;
using SharedBook.Api.Mapping;
using SharedBook.Application.Reactions;
using SharedBook.Contracts.Reactions;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using ContractVisibility = SharedBook.Contracts.Reactions.ReactionVisibility;

namespace SharedBook.Api.Endpoints;

/// <summary>Les vocaux : les publier, les écouter, et éteindre leur pastille « nouveau ».</summary>
internal static class VoiceEndpoints
{
    public static IEndpointRouteBuilder MapVoiceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPut("/books/{bookId:guid}/chapters/{chapter:int}/voice-reactions/{reactionId:guid}", PutAsync)
            .Accepts<Stream>(VoiceRecordings.ContentType)
            .WithTags("Vocaux");

        var voices = app.MapGroup("/reactions/{reactionId:guid}").WithTags("Vocaux");
        voices.MapGet("/voice", GetAsync);
        voices.MapPut("/listened", MarkListenedAsync);

        return app;
    }

    /// <summary>
    /// Publie un vocal : le corps de la requête est le fichier audio. L'identifiant est choisi par l'app,
    /// d'où un PUT : renvoyer le même vocal après une coupure réseau ne le publie pas deux fois (200 au lieu de 201).
    /// Sans <c>?visibility=friends</c> ou <c>private</c>, c'est la visibilité par défaut de l'auteur qui s'applique.
    /// </summary>
    private static async Task<Results<Created<PostedReactionResponse>, Ok<PostedReactionResponse>>> PutAsync(
        Guid bookId,
        int chapter,
        Guid reactionId,
        string? visibility,
        HttpRequest request,
        ClaimsPrincipal user,
        PostVoiceReactionHandler handler,
        CancellationToken cancellationToken)
    {
        var chosenVisibility = ParseVisibility(visibility);
        await using var recording = await ReadRecordingAsync(request, cancellationToken);

        var posted = await handler.HandleAsync(
            new PostVoiceReactionCommand(
                user.GetUserId(),
                new BookId(bookId),
                chapter,
                new ReactionId(reactionId),
                recording,
                chosenVisibility?.ToDomain()),
            cancellationToken);

        var response = new PostedReactionResponse(posted.Id.Value);
        return posted.Created
            ? TypedResults.Created($"/reactions/{posted.Id.Value}/voice", response)
            : TypedResults.Ok(response);
    }

    /// <summary>Le fichier audio d'un vocal, si l'utilisateur peut en voir le contenu (404 sinon, sans dire pourquoi).</summary>
    private static async Task<FileStreamHttpResult> GetAsync(
        Guid reactionId,
        ClaimsPrincipal user,
        GetVoiceRecordingHandler handler,
        CancellationToken cancellationToken)
    {
        var recording = await handler.HandleAsync(
            new GetVoiceRecordingQuery(user.GetUserId(), new ReactionId(reactionId)),
            cancellationToken);

        // ASP.NET ferme le flux une fois la réponse envoyée.
        return TypedResults.Stream(recording, VoiceRecordings.ContentType);
    }

    /// <summary>L'utilisateur a écouté ce vocal : sa pastille « nouveau » s'éteint. À répéter sans crainte.</summary>
    private static async Task<NoContent> MarkListenedAsync(
        Guid reactionId,
        ClaimsPrincipal user,
        MarkVoiceListenedHandler handler,
        CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new MarkVoiceListenedCommand(user.GetUserId(), new ReactionId(reactionId)), cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>
    /// Le corps de la requête, gardé en mémoire : lire la durée oblige à se déplacer dans le fichier,
    /// et un vocal pèse peu. Au-delà de la limite, on s'arrête de lire (413).
    /// </summary>
    private static async Task<MemoryStream> ReadRecordingAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        if (request.ContentLength > VoiceRecordings.MaxFileBytes)
        {
            throw TooLarge();
        }

        var recording = new MemoryStream();
        var buffer = new byte[81_920];
        int read;
        while ((read = await request.Body.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (recording.Length + read > VoiceRecordings.MaxFileBytes)
            {
                await recording.DisposeAsync();
                throw TooLarge();
            }

            recording.Write(buffer, 0, read);
        }

        recording.Position = 0;
        return recording;
    }

    /// <summary>« friends » ou « private », en toutes lettres : pas de nombre, comme dans le JSON.</summary>
    private static ContractVisibility? ParseVisibility(string? visibility)
    {
        if (visibility is null)
        {
            return null;
        }

        var name = Enum.GetNames<ContractVisibility>()
            .FirstOrDefault(name => string.Equals(name, visibility, StringComparison.OrdinalIgnoreCase));

        return name is null
            ? throw new BadHttpRequestException($"Visibilité inconnue : « {visibility} » (friends ou private).")
            : Enum.Parse<ContractVisibility>(name);
    }

    private static BadHttpRequestException TooLarge() =>
        new(
            $"Un vocal ne peut pas dépasser {VoiceRecordings.MaxFileBytes / (1024 * 1024)} Mo.",
            StatusCodes.Status413PayloadTooLarge);
}
