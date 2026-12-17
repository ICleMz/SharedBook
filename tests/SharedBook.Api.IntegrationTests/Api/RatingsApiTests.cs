using System.Net;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Books;
using SharedBook.Contracts.Readings;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// Les notes de bout en bout, sur une vraie base SQL Server : c'est elle qui calcule la moyenne.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class RatingsApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ThreeReadersRate_TheAverageIsPublic_TheRatingsStayAmongFriends()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        using var chloe = await database.SignInAsNewUserAsync("Chloé");
        await database.MakeFriendsAsync(lea, manon);
        var title = $"L'Écume des jours {Guid.NewGuid():N}";
        var bookId = await AddBookAsync(lea, title);

        // Trois lectrices l'ont déjà lu, avant SharedBook, et le notent.
        foreach (var (reader, stars) in new[] { (lea, 4), (manon, 5), (chloe, 4) })
        {
            var started = await reader.Client.PostAsJsonAsync($"/books/{bookId}/reading", new StartReadingRequest(AlreadyRead: true), Cancellation);
            Assert.Equal(HttpStatusCode.Created, started.StatusCode);
            var rated = await reader.Client.PutAsJsonAsync($"/books/{bookId}/reading/rating", new RateBookRequest(stars), Cancellation);
            Assert.Equal(HttpStatusCode.NoContent, rated.StatusCode);
        }

        var ratings = await lea.Client.GetFromJsonAsync<BookRatingsResponse>($"/books/{bookId}/ratings", Cancellation);
        Assert.Equal(3, ratings!.Count);
        Assert.Equal(4.3, ratings.Average);
        Assert.Equal(4, ratings.Mine);
        Assert.Equal([new FriendRatingResponse("Manon", 5)], ratings.Friends); // pas Chloé : elle n'est pas son amie

        // La recherche montre la même moyenne.
        var found = Assert.Single((await lea.Client.GetFromJsonAsync<List<CatalogBookResponse>>(
            $"/books/search?q={Uri.EscapeDataString(title)}", Cancellation))!);
        Assert.Equal(3, found.RatingCount);
        Assert.Equal(4.3, found.AverageRating);

        // Et ma lecture garde ma note.
        var reading = await lea.Client.GetFromJsonAsync<ReadingResponse>($"/books/{bookId}/reading", Cancellation);
        Assert.Equal(4, reading!.Rating);
        Assert.NotNull(reading.FinishedAt);
    }

    [Fact]
    public async Task RatingABookInProgress_IsRefused()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var bookId = await AddBookAsync(lea, $"Le Rouge et le Noir {Guid.NewGuid():N}");
        (await lea.Client.PostAsync($"/books/{bookId}/reading", null, Cancellation)).EnsureSuccessStatusCode();

        var response = await lea.Client.PutAsJsonAsync($"/books/{bookId}/reading/rating", new RateBookRequest(4), Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RatingOutOfRange_IsRefused()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var bookId = await AddBookAsync(lea, $"Candide {Guid.NewGuid():N}");
        await lea.Client.PostAsJsonAsync($"/books/{bookId}/reading", new StartReadingRequest(AlreadyRead: true), Cancellation);

        var response = await lea.Client.PutAsJsonAsync($"/books/{bookId}/reading/rating", new RateBookRequest(6), Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Guid> AddBookAsync(SignedInUser reader, string title)
    {
        var published = database.Catalog.Publish(title, "Auteur de test");
        var added = await reader.Client.PostAsJsonAsync("/books", new AddBookRequest(published.Isbn.Value), Cancellation);
        return (await added.Content.ReadFromJsonAsync<BookResponse>(Cancellation))!.Id;
    }
}
