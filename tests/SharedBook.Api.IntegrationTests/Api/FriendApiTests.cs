using System.Net;
using System.Net.Http.Json;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Contracts.Friends;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Domain.Books;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.Api;

[Collection(DatabaseCollection.Name)]
public sealed class FriendApiTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Profile_ShowsAFriendCodeToShare()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        Assert.True(FriendCode.TryParse(lea.FriendCode, out _));
    }

    [Fact]
    public async Task RequestThenAccept_MakesThemFriends()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");

        // Léa a envoyé son code par message ; Manon le tape, en minuscules et sans tiret.
        var request = await manon.Client.PostAsJsonAsync(
            "/friends/requests", new SendFriendRequestRequest(lea.FriendCode.Replace("-", string.Empty, StringComparison.Ordinal).ToLowerInvariant()), Cancellation);
        Assert.Equal(HttpStatusCode.Created, request.StatusCode);

        Assert.Equal("Manon", Assert.Single((await GetFriendsAsync(lea)).IncomingRequests).DisplayName);
        Assert.Equal("Léa", Assert.Single((await GetFriendsAsync(manon)).OutgoingRequests).DisplayName);

        var accept = await lea.Client.PostAsync($"/friends/requests/{manon.Id.Value}/accept", null, Cancellation);
        Assert.Equal(HttpStatusCode.NoContent, accept.StatusCode);

        var leasFriends = await GetFriendsAsync(lea);
        Assert.Equal(manon.Id.Value, Assert.Single(leasFriends.Friends).UserId);
        Assert.Empty(leasFriends.IncomingRequests);
        Assert.Equal(lea.Id.Value, Assert.Single((await GetFriendsAsync(manon)).Friends).UserId);
    }

    [Fact]
    public async Task RequestingSomeoneWhoAlreadyAsked_MakesThemFriendsAtOnce()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await SendRequestAsync(manon, lea.FriendCode);

        var response = await SendRequestAsync(lea, manon.FriendCode);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True((await response.Content.ReadFromJsonAsync<SentFriendRequestResponse>(Cancellation))!.AreNowFriends);
        Assert.Single((await GetFriendsAsync(lea)).Friends);
    }

    [Fact]
    public async Task DecliningARequest_RemovesIt()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var stranger = await database.SignInAsNewUserAsync("Inconnu");
        await SendRequestAsync(stranger, lea.FriendCode);

        var decline = await lea.Client.DeleteAsync($"/friends/{stranger.Id.Value}", Cancellation);

        Assert.Equal(HttpStatusCode.NoContent, decline.StatusCode);
        Assert.Empty((await GetFriendsAsync(lea)).IncomingRequests);
        Assert.Empty((await GetFriendsAsync(stranger)).OutgoingRequests);
    }

    [Fact]
    public async Task RemovingAFriend_HidesTheirReactionsAgain()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await database.MakeFriendsAsync(lea, manon);
        var book = Book.Create("Le Grand Meaulnes", ["Alain-Fournier"]);
        await database.SaveAsync(book);
        foreach (var reader in new[] { lea, manon })
        {
            (await reader.Client.PostAsync($"/books/{book.Id.Value}/reading", null, Cancellation)).EnsureSuccessStatusCode();
        }

        await manon.Client.PostAsJsonAsync(
            $"/books/{book.Id.Value}/chapters/1/reactions", new PostReactionRequest(new EmotionReactionContent(Emotion.Love)), Cancellation);
        await lea.Client.PostAsJsonAsync($"/books/{book.Id.Value}/reading/finished-chapters", new FinishChapterRequest(1), Cancellation);
        Assert.Single(await GetReactionsAsync(lea, book));

        await lea.Client.DeleteAsync($"/friends/{manon.Id.Value}", Cancellation);

        Assert.Empty(await GetReactionsAsync(lea, book));
    }

    [Theory]
    [InlineData("pas-un-code", HttpStatusCode.BadRequest)] // mal formé
    [InlineData("2345-6789", HttpStatusCode.NotFound)] // bien formé, mais personne ne l'a
    public async Task SendRequest_InvalidOrUnknownCode_IsRefused(string code, HttpStatusCode expected)
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        Assert.Equal(expected, (await SendRequestAsync(lea, code)).StatusCode);
    }

    [Fact]
    public async Task SendRequest_OwnCode_Returns400()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");

        Assert.Equal(HttpStatusCode.BadRequest, (await SendRequestAsync(lea, lea.FriendCode)).StatusCode);
    }

    [Fact]
    public async Task SendRequest_Twice_Returns409()
    {
        using var lea = await database.SignInAsNewUserAsync("Léa");
        using var manon = await database.SignInAsNewUserAsync("Manon");
        await SendRequestAsync(lea, manon.FriendCode);

        Assert.Equal(HttpStatusCode.Conflict, (await SendRequestAsync(lea, manon.FriendCode)).StatusCode);
    }

    private static Task<HttpResponseMessage> SendRequestAsync(SignedInUser from, string friendCode) =>
        from.Client.PostAsJsonAsync("/friends/requests", new SendFriendRequestRequest(friendCode), Cancellation);

    private static async Task<FriendsResponse> GetFriendsAsync(SignedInUser user) =>
        (await user.Client.GetFromJsonAsync<FriendsResponse>("/friends", Cancellation))!;

    private static async Task<List<ReactionResponse>> GetReactionsAsync(SignedInUser viewer, Book book) =>
        (await viewer.Client.GetFromJsonAsync<List<ReactionResponse>>($"/books/{book.Id.Value}/chapters/1/reactions", Cancellation))!;
}
