using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Authentication;
using SharedBook.Contracts.Readings;
using SharedBook.Contracts.Users;
using SharedBook.Domain.Books;

namespace SharedBook.Api.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class MyReadingsApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task MyReadings_ShowProgressAndFriendsReadingTheSameBook()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await database.MakeFriendsAsync(lea, manon);
        var book = Book.Create("Les Misérables", ["Victor Hugo"]);
        await database.SaveAsync(book);
        foreach (var reader in new[] { lea, manon })
        {
            (await reader.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation)).EnsureSuccessStatusCode();
        }

        await lea.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(7), Cancellation);

        var readings = await lea.Client.GetFromJsonAsync<List<MyReadingResponse>>("/readings", Cancellation);

        var reading = Assert.Single(readings!);
        Assert.Equal("Les Misérables", reading.Title);
        Assert.Equal(8, reading.CurrentChapter);
        Assert.Equal(["Manon"], reading.FriendsReading);
    }

    [Fact]
    public async Task DevelopmentSignIn_TheSameNameLeadsToTheSameAccount()
    {
        // En développement (comme ici), on se connecte par simple nom, sans Google.
        using var client = database.CreateApiClient();
        var name = $"Testeur {Guid.NewGuid():N}"[..20];

        var first = await SignInForDevelopmentAsync(client, name);
        var second = await SignInForDevelopmentAsync(client, name.ToUpperInvariant());

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(name, first.DisplayName);
    }

    private static async Task<CurrentUserResponse> SignInForDevelopmentAsync(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/auth/dev", new DevelopmentSignInRequest(name), Cancellation);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var tokens = (await response.Content.ReadFromJsonAsync<AuthTokensResponse>(Cancellation))!;

        using var request = new HttpRequestMessage(HttpMethod.Get, "/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        var profile = await client.SendAsync(request, Cancellation);
        return (await profile.Content.ReadFromJsonAsync<CurrentUserResponse>(Cancellation))!;
    }
}
