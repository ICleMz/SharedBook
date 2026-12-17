using System.Net;

namespace SharedBook.Mobile.Core.Api;

/// <summary>
/// Une erreur renvoyée par l'API. Son message vient du serveur, en français, prêt à être affiché
/// (« Le chapitre 2 est déjà terminé… »).
/// </summary>
public sealed class ApiException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}
