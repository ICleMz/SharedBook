using System.Net;
using System.Text;

namespace SharedBook.Api.IntegrationTests.Catalog;

/// <summary>
/// Remplace Internet dans un HttpClient : renvoie des réponses préparées à l'avance,
/// et garde la liste des adresses demandées pour qu'on puisse les vérifier.
/// </summary>
internal sealed class FakeHttpHandler(Func<Uri, (HttpStatusCode Status, string Body)> respond) : HttpMessageHandler
{
    private readonly List<Uri> _requests = [];

    public FakeHttpHandler(HttpStatusCode status, string body)
        : this(_ => (status, body))
    {
    }

    /// <summary>Les adresses demandées, dans l'ordre d'arrivée (les requêtes peuvent partir en parallèle).</summary>
    public IReadOnlyList<Uri> Requests
    {
        get
        {
            lock (_requests)
            {
                return [.. _requests];
            }
        }
    }

    public static FakeHttpHandler Json(string json) => new(HttpStatusCode.OK, json);

    /// <summary>Une réponse par adresse : la première règle dont le texte apparaît dans l'adresse l'emporte ; sinon, 404.</summary>
    public static FakeHttpHandler JsonByAddress(params (string AddressContains, string Json)[] rules) =>
        new(uri => rules.FirstOrDefault(rule => uri.ToString().Contains(rule.AddressContains, StringComparison.Ordinal)) is { Json: { } json }
            ? (HttpStatusCode.OK, json)
            : (HttpStatusCode.NotFound, "{}"));

    public HttpClient CreateClient(string baseAddress) => new(this) { BaseAddress = new Uri(baseAddress) };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        lock (_requests)
        {
            _requests.Add(request.RequestUri!);
        }

        var (status, body) = respond(request.RequestUri!);
        return Task.FromResult(new HttpResponseMessage(status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
    }
}
