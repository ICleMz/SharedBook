using System.Net;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Contracts.Users;
using SharedBook.Domain.Books;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// Les modes de lecture de bout en bout : ce que Léa voit de la réaction que Manon a laissée plus loin qu'elle.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ReadingModesApiTests(SqlServerFixture database)
{
    private const string ManonsWords = "Je n'en reviens pas !";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task UpcomingReactions_FollowTheModeOfTheReading()
    {
        var (lea, bookId) = await LeaBehindManonAsync();
        using var _ = lea;

        // Repères (le mode par défaut) : où, qui, mais pas quoi. Le texte ne quitte même pas le serveur.
        var landmarksJson = await lea.Client.GetStringAsync($"/books/{bookId}/reading/upcoming-reactions", Cancellation);
        Assert.DoesNotContain("reviens", landmarksJson, StringComparison.Ordinal);
        var landmark = Assert.Single(await GetUpcomingAsync(lea, bookId));
        Assert.Equal(5, landmark.Chapter);
        Assert.Equal("Manon", landmark.AuthorName);
        Assert.False(landmark.IsVoice);
        Assert.Null(landmark.Content);

        // Tout voir : le contenu aussi.
        await ChangeModeAsync(lea, bookId, ReadingMode.Everything);
        var everything = Assert.Single(await GetUpcomingAsync(lea, bookId));
        Assert.Equal(new TextReactionContent(ManonsWords), everything.Content);

        // Surprise : plus rien.
        await ChangeModeAsync(lea, bookId, ReadingMode.Surprise);
        Assert.Empty(await GetUpcomingAsync(lea, bookId));

        var reading = await lea.Client.GetFromJsonAsync<ReadingResponse>($"/books/{bookId}/reading", Cancellation);
        Assert.Equal(ReadingMode.Surprise, reading!.Mode);
    }

    [Fact]
    public async Task LongSession_UnlocksEveryChapterPassed()
    {
        var (lea, bookId) = await LeaBehindManonAsync();
        using var _ = lea;

        // Léa lit du chapitre 1 au 6 d'une traite, puis regarde tout ce qu'elle a débloqué.
        (await lea.Client.PostAsJsonAsync($"/books/{bookId}/reading/finished-chapters", new FinishChapterRequest(6), Cancellation))
            .EnsureSuccessStatusCode();

        var unlocked = await lea.Client.GetFromJsonAsync<List<ReactionResponse>>(
            $"/books/{bookId}/reactions?fromChapter=1&toChapter=6",
            Cancellation);

        var reaction = Assert.Single(unlocked!);
        Assert.Equal(5, reaction.Chapter);
        Assert.Equal(new TextReactionContent(ManonsWords), reaction.Content);
        Assert.Empty(await GetUpcomingAsync(lea, bookId));
    }

    [Fact]
    public async Task DefaultReadingMode_AppliesToTheNextBooks()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var me = await lea.Client.GetFromJsonAsync<CurrentUserResponse>("/me", Cancellation);
        Assert.Equal(ReadingMode.Landmarks, me!.DefaultReadingMode);

        var response = await lea.Client.PutAsJsonAsync("/me/reading-mode", new ChangeReadingModeRequest(ReadingMode.Surprise), Cancellation);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var bookId = await CreateBookAsync();
        (await lea.Client.PostAsync($"/books/{bookId}/reading", null, Cancellation)).EnsureSuccessStatusCode();
        var reading = await lea.Client.GetFromJsonAsync<ReadingResponse>($"/books/{bookId}/reading", Cancellation);
        Assert.Equal(ReadingMode.Surprise, reading!.Mode);
    }

    [Fact]
    public async Task UnknownMode_IsRefused()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        var response = await lea.Client.PutAsync(
            "/me/reading-mode",
            new StringContent("""{ "mode": "spoilers" }""", System.Text.Encoding.UTF8, "application/json"),
            Cancellation);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>
    /// Léa et Manon sont amies et lisent le même livre. Manon, au chapitre 5, y laisse un texte ;
    /// Léa n'a encore terminé aucun chapitre.
    /// </summary>
    private async Task<(SignedInUser Lea, Guid BookId)> LeaBehindManonAsync()
    {
        var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await database.MakeFriendsAsync(lea, manon);

        var bookId = await CreateBookAsync();
        foreach (var reader in new[] { lea, manon })
        {
            (await reader.Client.PostAsync($"/books/{bookId}/reading", null, Cancellation)).EnsureSuccessStatusCode();
        }

        (await manon.Client.PostAsJsonAsync($"/books/{bookId}/reading/finished-chapters", new FinishChapterRequest(4), Cancellation))
            .EnsureSuccessStatusCode();
        (await manon.Client.PostAsJsonAsync(
            $"/books/{bookId}/chapters/5/reactions",
            new PostReactionRequest(new TextReactionContent(ManonsWords), ReactionVisibility.Friends),
            Cancellation)).EnsureSuccessStatusCode();

        return (lea, bookId);
    }

    private async Task<Guid> CreateBookAsync()
    {
        var book = Book.Create("Les Misérables", ["Victor Hugo"]);
        await database.SaveAsync(book);
        return book.Id.Value;
    }

    private static async Task<List<UpcomingReactionResponse>> GetUpcomingAsync(SignedInUser reader, Guid bookId) =>
        (await reader.Client.GetFromJsonAsync<List<UpcomingReactionResponse>>(
            $"/books/{bookId}/reading/upcoming-reactions",
            Cancellation))!;

    private static async Task ChangeModeAsync(SignedInUser reader, Guid bookId, ReadingMode mode)
    {
        var response = await reader.Client.PutAsJsonAsync($"/books/{bookId}/reading/mode", new ChangeReadingModeRequest(mode), Cancellation);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
