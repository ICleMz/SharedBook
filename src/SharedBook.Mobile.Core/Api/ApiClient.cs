using System.Net.Http.Json;
using SharedBook.Contracts.Books;
using SharedBook.Contracts.Friends;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Contracts.Users;

namespace SharedBook.Mobile.Core.Api;

/// <summary>
/// Les routes de l'API réservées à un utilisateur connecté. Le jeton d'accès est ajouté à chaque requête
/// par l'AuthenticationHandler : ce client n'a pas à s'en soucier.
/// </summary>
public interface IApiClient
{
    Task<CurrentUserResponse> GetMeAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<MyReadingResponse>> GetMyReadingsAsync(CancellationToken cancellationToken);

    Task<BookResponse> GetBookAsync(Guid bookId, CancellationToken cancellationToken);

    Task<ReadingResponse> GetReadingAsync(Guid bookId, CancellationToken cancellationToken);

    Task StartReadingAsync(Guid bookId, CancellationToken cancellationToken);

    Task FinishChapterAsync(Guid bookId, int chapter, CancellationToken cancellationToken);

    Task FinishBookAsync(Guid bookId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReactionResponse>> GetChapterReactionsAsync(Guid bookId, int chapter, CancellationToken cancellationToken);

    Task PostReactionAsync(Guid bookId, int chapter, PostReactionRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogBookResponse>> SearchBooksAsync(string text, CancellationToken cancellationToken);

    Task<BookResponse> AddBookAsync(string isbn, CancellationToken cancellationToken);

    Task<FriendsResponse> GetFriendsAsync(CancellationToken cancellationToken);

    Task<SentFriendRequestResponse> SendFriendRequestAsync(string friendCode, CancellationToken cancellationToken);

    Task AcceptFriendRequestAsync(Guid requesterId, CancellationToken cancellationToken);

    Task RemoveFriendAsync(Guid userId, CancellationToken cancellationToken);
}

public sealed class ApiClient(HttpClient httpClient) : IApiClient
{
    public Task<CurrentUserResponse> GetMeAsync(CancellationToken cancellationToken) =>
        GetAsync<CurrentUserResponse>("me", cancellationToken);

    public async Task<IReadOnlyList<MyReadingResponse>> GetMyReadingsAsync(CancellationToken cancellationToken) =>
        await GetAsync<List<MyReadingResponse>>("readings", cancellationToken);

    public Task<BookResponse> GetBookAsync(Guid bookId, CancellationToken cancellationToken) =>
        GetAsync<BookResponse>($"books/{bookId}", cancellationToken);

    public Task<ReadingResponse> GetReadingAsync(Guid bookId, CancellationToken cancellationToken) =>
        GetAsync<ReadingResponse>($"books/{bookId}/reading", cancellationToken);

    public Task StartReadingAsync(Guid bookId, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/reading", body: null, cancellationToken);

    public Task FinishChapterAsync(Guid bookId, int chapter, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/reading/finished-chapters", new FinishChapterRequest(chapter), cancellationToken);

    public Task FinishBookAsync(Guid bookId, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/reading/finish", body: null, cancellationToken);

    public async Task<IReadOnlyList<ReactionResponse>> GetChapterReactionsAsync(Guid bookId, int chapter, CancellationToken cancellationToken) =>
        await GetAsync<List<ReactionResponse>>($"books/{bookId}/chapters/{chapter}/reactions", cancellationToken);

    public Task PostReactionAsync(Guid bookId, int chapter, PostReactionRequest request, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/chapters/{chapter}/reactions", request, cancellationToken);

    public async Task<IReadOnlyList<CatalogBookResponse>> SearchBooksAsync(string text, CancellationToken cancellationToken) =>
        await GetAsync<List<CatalogBookResponse>>($"books/search?q={Uri.EscapeDataString(text)}", cancellationToken);

    public Task<BookResponse> AddBookAsync(string isbn, CancellationToken cancellationToken) =>
        PostAsync<BookResponse>("books", new AddBookRequest(isbn), cancellationToken);

    public Task<FriendsResponse> GetFriendsAsync(CancellationToken cancellationToken) =>
        GetAsync<FriendsResponse>("friends", cancellationToken);

    public Task<SentFriendRequestResponse> SendFriendRequestAsync(string friendCode, CancellationToken cancellationToken) =>
        PostAsync<SentFriendRequestResponse>("friends/requests", new SendFriendRequestRequest(friendCode), cancellationToken);

    public Task AcceptFriendRequestAsync(Guid requesterId, CancellationToken cancellationToken) =>
        PostAsync($"friends/requests/{requesterId}/accept", body: null, cancellationToken);

    public async Task RemoveFriendAsync(Guid userId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.DeleteAsync($"friends/{userId}", cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
    }

    private async Task<T> GetAsync<T>(string uri, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(uri, cancellationToken);
        return await response.ReadAsync<T>(cancellationToken);
    }

    private async Task PostAsync(string uri, object? body, CancellationToken cancellationToken)
    {
        using var response = body is null
            ? await httpClient.PostAsync(uri, content: null, cancellationToken)
            : await httpClient.PostAsJsonAsync(uri, body, cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
    }

    private async Task<T> PostAsync<T>(string uri, object body, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PostAsJsonAsync(uri, body, cancellationToken);
        return await response.ReadAsync<T>(cancellationToken);
    }
}
