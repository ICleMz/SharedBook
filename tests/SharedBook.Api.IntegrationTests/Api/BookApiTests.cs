using System.Net;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Books;
using SharedBook.Contracts.Reactions;

namespace SharedBook.Api.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class BookApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FromSearchToFirstReaction()
    {
        // Le parcours complet d'une lectrice : chercher un livre, l'ajouter, le commencer, réagir.
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var title = $"Les Hauts de Hurlevent {Guid.NewGuid():N}";
        database.Catalog.Publish(title, "Emily Brontë");

        var found = Assert.Single(await SearchAsync(lea, title));
        Assert.Null(found.BookId);

        var added = await lea.Client.PostAsJsonAsync("/books", new AddBookRequest(found.Isbn), Cancellation);
        Assert.Equal(HttpStatusCode.Created, added.StatusCode);
        var book = (await added.Content.ReadFromJsonAsync<BookResponse>(Cancellation))!;
        Assert.Equal(title, book.Title);
        Assert.Equal(["Emily Brontë"], book.Authors);
        Assert.Equal($"/books/{book.Id}", added.Headers.Location?.OriginalString);

        (await lea.Client.PostAsync($"/books/{book.Id}/reading", null, Cancellation)).EnsureSuccessStatusCode();
        var reaction = await lea.Client.PostAsJsonAsync(
            $"/books/{book.Id}/chapters/1/reactions",
            new PostReactionRequest(new EmotionReactionContent(Emotion.Sadness)),
            Cancellation);
        Assert.Equal(HttpStatusCode.Created, reaction.StatusCode);
    }

    [Fact]
    public async Task AddBook_AlreadyAdded_ReturnsTheSameBook()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        var catalogBook = database.Catalog.Publish("Orgueil et Préjugés", "Jane Austen");
        var first = await AddAsync(lea, catalogBook.Isbn.Value);

        // Manon ajoute le même livre, saisi avec des tirets : elle retrouve celui de Léa, et donc les mêmes réactions.
        var isbnWithDashes = catalogBook.Isbn.Value.Insert(3, "-").Insert(5, "-");
        var second = await manon.Client.PostAsJsonAsync("/books", new AddBookRequest(isbnWithDashes), Cancellation);

        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(first.Id, (await second.Content.ReadFromJsonAsync<BookResponse>(Cancellation))!.Id);
    }

    [Fact]
    public async Task Search_FlagsBooksAlreadyInSharedBook()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var title = $"Madame Bovary {Guid.NewGuid():N}";
        var catalogBook = database.Catalog.Publish(title, "Gustave Flaubert");
        var book = await AddAsync(lea, catalogBook.Isbn.Value);

        var found = Assert.Single(await SearchAsync(lea, title));

        Assert.Equal(book.Id, found.BookId);
    }

    [Fact]
    public async Task AddBook_InvalidIsbn_Returns400()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        var response = await lea.Client.PostAsJsonAsync("/books", new AddBookRequest("978-2-07-036002-5"), Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AddBook_IsbnUnknownToTheCatalogs_Returns404()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        var response = await lea.Client.PostAsJsonAsync("/books", new AddBookRequest(FakeCatalog.NewIsbn().Value), Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetBook_ReturnsTheBook_Or404()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await AddAsync(lea, database.Catalog.Publish("Germinal", "Émile Zola").Isbn.Value);

        var found = await lea.Client.GetFromJsonAsync<BookResponse>($"/books/{book.Id}", Cancellation);
        var unknown = await lea.Client.GetAsync($"/books/{Guid.NewGuid()}", Cancellation);

        Assert.Equal("Germinal", found?.Title);
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task Search_CatalogsDown_Returns503()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        var response = await lea.Client.GetAsync($"/books/search?q={FakeCatalog.OutageKeyword}", Cancellation);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    private static async Task<List<CatalogBookResponse>> SearchAsync(SignedInUser user, string text) =>
        (await user.Client.GetFromJsonAsync<List<CatalogBookResponse>>(
            $"/books/search?q={Uri.EscapeDataString(text)}", Cancellation))!;

    private static async Task<BookResponse> AddAsync(SignedInUser user, string isbn)
    {
        var response = await user.Client.PostAsJsonAsync("/books", new AddBookRequest(isbn), Cancellation);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<BookResponse>(Cancellation))!;
    }
}
