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
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int Status, string Title)? response = exception switch
        {
            DomainException => (StatusCodes.Status400BadRequest, "Règle non respectée"),
            AuthenticationFailedException => (StatusCodes.Status401Unauthorized, "Connexion refusée"),
            NotFoundException => (StatusCodes.Status404NotFound, "Introuvable"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflit"),
            _ => null,
        };

        if (response is not { } known)
        {
            return false;
        }

        httpContext.Response.StatusCode = known.Status;

        // Ces messages sont écrits pour être lus : l'app peut les afficher tels quels.
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = { Status = known.Status, Title = known.Title, Detail = exception.Message },
        });
    }
}
