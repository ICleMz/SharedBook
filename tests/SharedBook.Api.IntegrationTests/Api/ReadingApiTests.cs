using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Readings;
using SharedBook.Domain.Books;

namespace SharedBook.Api.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class ReadingApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task StartReading_ThenProgressUntilTheEnd()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();

        var start = await lea.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation);
        Assert.Equal(HttpStatusCode.Created, start.StatusCode);
        Assert.Equal($"/books/{book.Id.Value}/reading", start.Headers.Location?.OriginalString);
        Assert.Equal(1, (await GetReadingAsync(lea, book)).CurrentChapter);

        var finishChapter = await lea.Client.PostAsJsonAsync(
            $"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(3), Cancellation);
        Assert.Equal(HttpStatusCode.NoContent, finishChapter.StatusCode);
        Assert.Equal(4, (await GetReadingAsync(lea, book)).CurrentChapter);

        var finishBook = await lea.Client.PostAsync($"/books/{book.Id.Value}/reading/finish", null, Cancellation);
        Assert.Equal(HttpStatusCode.NoContent, finishBook.StatusCode);
        Assert.NotNull((await GetReadingAsync(lea, book)).FinishedAt);
    }

    [Fact]
    public async Task StartReading_UnknownBook_Returns404()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        var response = await lea.Client.PostAsync($"/books/{Guid.NewGuid()}/reading", null, Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task StartReading_Twice_Returns409()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await lea.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation);

        var response = await lea.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task FinishChapter_GoingBack_Returns400WithTheReason()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await lea.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation);
        await lea.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(5), Cancellation);

        var response = await lea.Client.PostAsJsonAsync(
            $"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(2), Cancellation);

        // La règle vient du Domain, et son message arrive tel quel à l'app, prêt à être affiché.
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>(Cancellation);
        Assert.Equal("Le chapitre 2 est déjà terminé (dernier chapitre terminé : 5).", problem?.Detail);
    }

    [Fact]
    public async Task GetReading_BookNotStarted_Returns404()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();

        var response = await lea.Client.GetAsync($"/books/{book.Id.Value}/reading", Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Reading_WithoutToken_Returns401()
    {
        using var client = database.CreateApiClient();

        var response = await client.PostAsync($"/books/{Guid.NewGuid()}/reading", null, Cancellation);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<Book> CreateBookAsync()
    {
        var book = Book.Create("Le Comte de Monte-Cristo", ["Alexandre Dumas"]);
        await database.SaveAsync(book);
        return book;
    }

    private static async Task<ReadingResponse> GetReadingAsync(SignedInUser reader, Book book) =>
        (await reader.Client.GetFromJsonAsync<ReadingResponse>($"/books/{book.Id.Value}/reading", Cancellation))!;
}
