using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using SharedBook.Application.Common;
using SharedBook.Domain.Common;

namespace SharedBook.Api.ErrorHandling;

/// <summary>
/// Traduit les erreurs prévues du Domain et de l'Application en réponses HTTP, au format « Problem Details » (RFC 9457).
/// Les erreurs imprévues ne sont pas traitées ici : elles donnent une erreur 500, sans détail technique.
/// </summary>
internal sealed class ApplicationExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    private const string BadRequestTitle = "Requête invalide";

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int Status, string Title, string Detail)? response = exception switch
        {
            // Une requête mal formée : JSON illisible, contenu de réaction manquant…
            BadHttpRequestException badRequest => (badRequest.StatusCode, BadRequestTitle, badRequest.Message),

            // Un contenu de réaction sans son champ « type » : System.Text.Json le signale par une NotSupportedException,
            // et non par une JsonException comme les autres erreurs de format. C'est pourtant bien la requête qui est fautive.
            NotSupportedException when IsThrownBySystemTextJson(exception) =>
                (StatusCodes.Status400BadRequest, BadRequestTitle, "Le JSON envoyé ne correspond pas au format attendu."),

            // Ces messages-là sont écrits pour être lus : l'app peut les afficher tels quels.
            DomainException => (StatusCodes.Status400BadRequest, "Règle non respectée", exception.Message),
            InvalidInputException => (StatusCodes.Status400BadRequest, BadRequestTitle, exception.Message),
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Connexion refusée", exception.Message),
            NotFoundException => (StatusCodes.Status404NotFound, "Introuvable", exception.Message),
            ConflictException => (StatusCodes.Status409Conflict, "Conflit", exception.Message),
            CatalogUnavailableException => (StatusCodes.Status503ServiceUnavailable, "Catalogue indisponible", exception.Message),
            _ => null,
        };

        if (response is not { } known)
        {
            return false;
        }

        httpContext.Response.StatusCode = known.Status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = known.Status, Title = known.Title, Detail = known.Detail },
        });
    }

    private static bool IsThrownBySystemTextJson(Exception exception) =>
        exception.TargetSite?.DeclaringType?.Assembly == typeof(JsonSerializer).Assembly;
}
