using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Api.IntegrationTests.Voices;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Domain.Books;

namespace SharedBook.Api.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class VoiceApiTests(SqlServerFixture database)
{
    private static readonly byte[] Recording = TestRecordings.M4a(TimeSpan.FromSeconds(42.5));

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task TheMagicMoment_AFriendsVoiceUnlocksAtTheEndOfTheChapter_ThenLosesItsBadgeOnceHeard()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await database.MakeFriendsAsync(lea, manon);
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        await StartReadingAsync(manon, book);

        // Manon, plus avancée, laisse un vocal au chapitre 1.
        var voiceId = Guid.CreateVersion7();
        var posted = await PutVoiceAsync(manon, book, chapter: 1, voiceId, Recording);
        Assert.Equal(HttpStatusCode.Created, posted.StatusCode);
        Assert.Equal($"/reactions/{voiceId}/voice", posted.Headers.Location?.OriginalString);

        // Léa n'a pas fini le chapitre 1 : le vocal est « introuvable » pour elle.
        Assert.Equal(HttpStatusCode.NotFound, (await lea.Client.GetAsync($"/reactions/{voiceId}/voice", Cancellation)).StatusCode);

        // Elle le termine : le vocal apparaît, avec sa durée lue dans le fichier, et sa pastille « nouveau ».
        await lea.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(1), Cancellation);
        var json = await lea.Client.GetStringAsync($"/books/{book.Id.Value}/chapters/1/reactions", Cancellation);
        Assert.Contains("""
            "content":{"type":"voice","durationMs":42500}
            """, json, StringComparison.Ordinal);
        Assert.Contains("""
            "isUnheard":true
            """, json, StringComparison.Ordinal);

        // Elle l'écoute : c'est bien le fichier de Manon.
        using var voice = await lea.Client.GetAsync($"/reactions/{voiceId}/voice", Cancellation);
        Assert.Equal(HttpStatusCode.OK, voice.StatusCode);
        Assert.Equal("audio/mp4", voice.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Recording, await voice.Content.ReadAsByteArrayAsync(Cancellation));

        // La pastille s'éteint, même si l'app le signale deux fois.
        Assert.Equal(HttpStatusCode.NoContent, (await lea.Client.PutAsync($"/reactions/{voiceId}/listened", null, Cancellation)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await lea.Client.PutAsync($"/reactions/{voiceId}/listened", null, Cancellation)).StatusCode);
        Assert.False(Assert.Single(await ListAsync(lea, book, chapter: 1)).IsUnheard);

        // Son propre vocal n'a jamais de pastille.
        Assert.False(Assert.Single(await ListAsync(manon, book, chapter: 1)).IsUnheard);
    }

    [Fact]
    public async Task PutVoice_SentAgainAfterANetworkCut_IsNotPublishedTwice()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        var voiceId = Guid.CreateVersion7();

        var first = await PutVoiceAsync(lea, book, chapter: 1, voiceId, Recording);
        var second = await PutVoiceAsync(lea, book, chapter: 1, voiceId, Recording);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(voiceId, (await second.Content.ReadFromJsonAsync<PostedReactionResponse>(Cancellation))!.Id);
        Assert.Single(await ListAsync(lea, book, chapter: 1));
    }

    [Fact]
    public async Task PutVoice_IdAlreadyTakenBySomeoneElse_Returns409()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var chloe = await database.SignInAsNewUserAsync("Chloé");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        await StartReadingAsync(chloe, book);
        var voiceId = Guid.CreateVersion7();
        await PutVoiceAsync(lea, book, chapter: 1, voiceId, Recording);

        var response = await PutVoiceAsync(chloe, book, chapter: 1, voiceId, Recording);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    public static TheoryData<string, byte[], string?> InvalidVoices() => new()
    {
        { "pas un fichier audio", "Bonjour, je ne suis pas un vocal."u8.ToArray(), "friends" },
        { "plus de 3 minutes", TestRecordings.M4a(TimeSpan.FromMinutes(3.1)), "friends" },
        { "visibilité inconnue", Recording, "everyone" },
        { "visibilité en nombre", Recording, "1" },
    };

    [Theory]
    [MemberData(nameof(InvalidVoices))]
    public async Task PutVoice_Invalid_Returns400(string reason, byte[] recording, string? visibility)
    {
        _ = reason;
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);

        var response = await PutVoiceAsync(lea, book, chapter: 1, Guid.CreateVersion7(), recording, visibility);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await ListAsync(lea, book, chapter: 1));
    }

    [Fact]
    public async Task PutVoice_LargerThan5Megabytes_Returns413()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);

        var response = await PutVoiceAsync(lea, book, chapter: 1, Guid.CreateVersion7(), new byte[VoiceRecordings.MaxFileBytes + 1]);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    [Fact]
    public async Task Voice_SomeoneWhoIsNotAFriend_CannotHearIt()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var chloe = await database.SignInAsNewUserAsync("Chloé");
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        await StartReadingAsync(chloe, book);
        var voiceId = Guid.CreateVersion7();
        await PutVoiceAsync(lea, book, chapter: 1, voiceId, Recording);
        await chloe.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(1), Cancellation);

        Assert.Equal(HttpStatusCode.NotFound, (await chloe.Client.GetAsync($"/reactions/{voiceId}/voice", Cancellation)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await chloe.Client.PutAsync($"/reactions/{voiceId}/listened", null, Cancellation)).StatusCode);
    }

    [Fact]
    public async Task UpcomingReactions_InEverythingMode_FlagTheUnheardVoices()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await database.MakeFriendsAsync(lea, manon);
        var book = await CreateBookAsync();
        await StartReadingAsync(lea, book);
        await StartReadingAsync(manon, book);
        await manon.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(2), Cancellation);
        await PutVoiceAsync(manon, book, chapter: 3, Guid.CreateVersion7(), Recording);
        await lea.Client.PutAsJsonAsync($"/books/{book.Id.Value}/reading/mode", new ChangeReadingModeRequest(ReadingMode.Everything), Cancellation);

        var upcoming = Assert.Single((await lea.Client.GetFromJsonAsync<List<UpcomingReactionResponse>>(
            $"/books/{book.Id.Value}/reading/upcoming-reactions", Cancellation))!);

        Assert.True(upcoming.IsVoice);
        Assert.Equal(new VoiceReactionContent(42_500), upcoming.Content);
        Assert.True(upcoming.IsUnheard);
    }

    private async Task<Book> CreateBookAsync()
    {
        var book = Book.Create("Le Comte de Monte-Cristo", ["Alexandre Dumas"]);
        await database.SaveAsync(book);
        return book;
    }

    private static async Task StartReadingAsync(SignedInUser reader, Book book) =>
        (await reader.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation)).EnsureSuccessStatusCode();

    private static async Task<HttpResponseMessage> PutVoiceAsync(
        SignedInUser author,
        Book book,
        int chapter,
        Guid voiceId,
        byte[] recording,
        string? visibility = "friends")
    {
        using var content = new ByteArrayContent(recording);
        content.Headers.ContentType = new MediaTypeHeaderValue(VoiceRecordings.ContentType);
        var query = visibility is null ? string.Empty : $"?visibility={visibility}";

        return await author.Client.PutAsync(
            $"/books/{book.Id.Value}/chapters/{chapter}/voice-reactions/{voiceId}{query}",
            content,
            Cancellation);
    }

    private static async Task<List<ReactionResponse>> ListAsync(SignedInUser viewer, Book book, int chapter) =>
        (await viewer.Client.GetFromJsonAsync<List<ReactionResponse>>(
            $"/books/{book.Id.Value}/chapters/{chapter}/reactions", Cancellation))!;
}
