using System.Net;
using System.Net.Http.Json;
using System.Text;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Domain.Books;

namespace SharedBook.Api.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class ReactionApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TheMagicMoment_FinishingAChapterRevealsAFriendsReaction()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await database.MakeFriendsAsync(lea, manon);
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        await StartReadingAsync(manon, book);

        // Manon, plus avancée, réagit au chapitre 1.
        var posted = await PostAsync(manon, book, chapter: 1, new PostReactionRequest(new TextReactionContent("Quel début !")));
        Assert.Equal(HttpStatusCode.Created, posted.StatusCode);
        var reactionId = (await posted.Content.ReadFromJsonAsync<PostedReactionResponse>(Cancellation))!.Id;

        // Léa n'a pas fini le chapitre 1 : elle ne voit rien.
        Assert.Empty(await ListAsync(lea, book, chapter: 1));

        // Elle le termine : la réaction de Manon apparaît.
        await lea.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(1), Cancellation);

        var reaction = Assert.Single(await ListAsync(lea, book, chapter: 1));
        Assert.Equal(reactionId, reaction.Id);
        Assert.Equal("Manon", reaction.AuthorName);
        Assert.Equal(new TextReactionContent("Quel début !"), reaction.Content);
        Assert.Equal(ReactionVisibility.Friends, reaction.Visibility);
    }

    [Fact]
    public async Task Reactions_UseAReadableJsonFormat()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        await PostAsync(lea, book, chapter: 1, new PostReactionRequest(new EmotionReactionContent(Emotion.Love)));

        var json = await lea.Client.GetStringAsync($"/books/{book.Id.Value}/chapters/1/reactions", Cancellation);

        // Ce que l'app reçoit : des mots plutôt que des nombres, et un « type » qui dit quel contenu suit.
        Assert.Contains("""
            "content":{"type":"emotion","emotion":"love"}
            """, json, StringComparison.Ordinal);
        Assert.Contains("""
            "visibility":"friends"
            """, json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PostReaction_WithTheTypeAfterTheContent_IsAccepted()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);

        var response = await PostRawAsync(lea, book, chapter: 1, """{"content":{"text":"Superbe","type":"text"}}""");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"content":{"type":"voice","durationMs":1000}}""")] // un vocal se publie avec son fichier, pas en JSON
    [InlineData("""{"content":{"type":"emotion","emotion":"joy"}}""")] // émotion inconnue
    [InlineData("""{"content":{"type":"emotion","emotion":3}}""")] // nombre au lieu d'un mot
    [InlineData("""{"content":{"type":"text","text":"   "}}""")] // texte vide : refusé par le Domain
    [InlineData("""{"content":{"text":"Sans type"}}""")] // type de contenu absent
    [InlineData("""{"visibility":"friends"}""")] // pas de contenu
    public async Task PostReaction_InvalidContent_Returns400(string body)
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);

        var response = await PostRawAsync(lea, book, chapter: 1, body);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PostReaction_ChapterNotReachedYet_Returns400()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);

        var response = await PostAsync(lea, book, chapter: 7, new PostReactionRequest(new EmotionReactionContent(Emotion.Shock)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task<Book> CreateBookAsync()
    {
        var book = Book.Create("Le Comte de Monte-Cristo", ["Alexandre Dumas"]);
        await database.SaveAsync(book);
        return book;
    }

    private static async Task StartReadingAsync(SignedInUser reader, Book book) =>
        (await reader.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation)).EnsureSuccessStatusCode();

    private static Task<HttpResponseMessage> PostAsync(SignedInUser author, Book book, int chapter, PostReactionRequest request) =>
        author.Client.PostAsJsonAsync($"/books/{book.Id.Value}/chapters/{chapter}/reactions", request, Cancellation);

    private static Task<HttpResponseMessage> PostRawAsync(SignedInUser author, Book book, int chapter, string json) =>
        author.Client.PostAsync(
            $"/books/{book.Id.Value}/chapters/{chapter}/reactions",
            new StringContent(json, Encoding.UTF8, "application/json"),
            Cancellation);

    private static async Task<List<ReactionResponse>> ListAsync(SignedInUser viewer, Book book, int chapter) =>
        (await viewer.Client.GetFromJsonAsync<List<ReactionResponse>>(
            $"/books/{book.Id.Value}/chapters/{chapter}/reactions", Cancellation))!;
}
