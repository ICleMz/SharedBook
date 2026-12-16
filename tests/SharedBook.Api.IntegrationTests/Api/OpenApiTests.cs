using System.Net;
using SharedBook.Api.IntegrationTests.Persistence;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// La description OpenAPI de l'API (servie en développement) : elle documente les routes,
/// et pourra servir à générer le client HTTP de l'app.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class OpenApiTests(SqlServerFixture database)
{
    [Fact]
    public async Task OpenApiDocument_DescribesTheRoutes()
    {
        using var client = database.CreateApiClient();

        var response = await client.GetAsync("/openapi/v1.json", TestContext.Current.CancellationToken);
        var document = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("/books/{bookId}/chapters/{chapter}/reactions", document, StringComparison.Ordinal);
        Assert.Contains("/auth/google", document, StringComparison.Ordinal);
    }
}
