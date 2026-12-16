using System.Net;
using System.Text;

namespace SharedBook.Api.IntegrationTests.Catalog;

/// <summary>
/// Remplace Internet dans un HttpClient : renvoie une réponse préparée à l'avance,
/// et garde la liste des adresses demandées pour qu'on puisse les vérifier.
/// </summary>
internal sealed class FakeHttpHandler(HttpStatusCode status, string body) : HttpMessageHandler
{
    public List<Uri> Requests { get; } = [];

    public static FakeHttpHandler Json(string json) => new(HttpStatusCode.OK, json);

    public HttpClient CreateClient(string baseAddress) => new(this) { BaseAddress = new Uri(baseAddress) };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);
        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
    }
}
