using System.Net.Http.Json;
using System.Text.Json;

namespace SharedBook.Mobile.Core.Api;

internal static class HttpResponseExtensions
{
    /// <summary>
    /// Lève une ApiException si la réponse est une erreur, avec le message « Problem Details » écrit par l'API.
    /// </summary>
    public static async Task EnsureSuccessAsync(this HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        string? message = null;
        try
        {
            var problem = await response.Content.ReadFromJsonAsync<Problem>(cancellationToken);
            message = problem?.Detail ?? problem?.Title;
        }
        catch (JsonException)
        {
            // Pas de Problem Details (erreur réseau intermédiaire, par exemple) : message générique ci-dessous.
        }

        throw new ApiException(response.StatusCode, message ?? "SharedBook n'a pas pu répondre. Réessaie dans un instant.");
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await response.EnsureSuccessAsync(cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new ApiException(response.StatusCode, "Réponse vide de SharedBook.");
    }

    private sealed record Problem(string? Title, string? Detail);
}
