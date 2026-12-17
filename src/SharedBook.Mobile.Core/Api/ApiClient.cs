using System.Net.Http.Headers;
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

    /// <summary>Commence un livre ; avec <paramref name="alreadyRead"/>, l'ajoute comme déjà lu (terminé, prêt à être noté).</summary>
    Task StartReadingAsync(Guid bookId, bool alreadyRead, CancellationToken cancellationToken);

    Task RateBookAsync(Guid bookId, int stars, CancellationToken cancellationToken);

    /// <summary>La moyenne publique (anonyme), ma note, et celles de mes amis.</summary>
    Task<BookRatingsResponse> GetBookRatingsAsync(Guid bookId, CancellationToken cancellationToken);

    Task FinishChapterAsync(Guid bookId, int chapter, CancellationToken cancellationToken);

    Task FinishBookAsync(Guid bookId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ReactionResponse>> GetChapterReactionsAsync(Guid bookId, int chapter, CancellationToken cancellationToken);

    /// <summary>Les réactions visibles de plusieurs chapitres à la suite, dans l'ordre du livre.</summary>
    Task<IReadOnlyList<ReactionResponse>> GetReactionsAsync(Guid bookId, int fromChapter, int toChapter, CancellationToken cancellationToken);

    /// <summary>Les réactions de mes amis placées plus loin que moi, selon mon mode de lecture.</summary>
    Task<IReadOnlyList<UpcomingReactionResponse>> GetUpcomingReactionsAsync(Guid bookId, CancellationToken cancellationToken);

    Task ChangeReadingModeAsync(Guid bookId, ReadingMode mode, CancellationToken cancellationToken);

    Task ChangeDefaultReadingModeAsync(ReadingMode mode, CancellationToken cancellationToken);

    Task PostReactionAsync(Guid bookId, int chapter, PostReactionRequest request, CancellationToken cancellationToken);

    /// <summary>
    /// Publie un vocal, son fichier audio dans le corps de la requête. Renvoyer le même vocal (même identifiant)
    /// ne le publie pas deux fois : l'API le reconnaît.
    /// </summary>
    Task PutVoiceReactionAsync(
        Guid bookId,
        int chapter,
        Guid reactionId,
        ReactionVisibility visibility,
        Stream recording,
        CancellationToken cancellationToken);

    /// <summary>Télécharge le fichier audio d'un vocal dans ce flux.</summary>
    Task DownloadVoiceAsync(Guid reactionId, Stream destination, CancellationToken cancellationToken);

    /// <summary>J'ai écouté ce vocal : sa pastille « nouveau » s'éteint.</summary>
    Task MarkVoiceListenedAsync(Guid reactionId, CancellationToken cancellationToken);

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

    public Task StartReadingAsync(Guid bookId, bool alreadyRead, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/reading", new StartReadingRequest(alreadyRead), cancellationToken);

    public Task RateBookAsync(Guid bookId, int stars, CancellationToken cancellationToken) =>
        PutAsync($"books/{bookId}/reading/rating", new RateBookRequest(stars), cancellationToken);

    public Task<BookRatingsResponse> GetBookRatingsAsync(Guid bookId, CancellationToken cancellationToken) =>
        GetAsync<BookRatingsResponse>($"books/{bookId}/ratings", cancellationToken);

    public Task FinishChapterAsync(Guid bookId, int chapter, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/reading/finished-chapters", new FinishChapterRequest(chapter), cancellationToken);

    public Task FinishBookAsync(Guid bookId, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/reading/finish", body: null, cancellationToken);

    public async Task<IReadOnlyList<ReactionResponse>> GetChapterReactionsAsync(Guid bookId, int chapter, CancellationToken cancellationToken) =>
        await GetAsync<List<ReactionResponse>>($"books/{bookId}/chapters/{chapter}/reactions", cancellationToken);

    public async Task<IReadOnlyList<ReactionResponse>> GetReactionsAsync(
        Guid bookId,
        int fromChapter,
        int toChapter,
        CancellationToken cancellationToken) =>
        await GetAsync<List<ReactionResponse>>(
            $"books/{bookId}/reactions?fromChapter={fromChapter}&toChapter={toChapter}",
            cancellationToken);

    public async Task<IReadOnlyList<UpcomingReactionResponse>> GetUpcomingReactionsAsync(Guid bookId, CancellationToken cancellationToken) =>
        await GetAsync<List<UpcomingReactionResponse>>($"books/{bookId}/reading/upcoming-reactions", cancellationToken);

    public Task ChangeReadingModeAsync(Guid bookId, ReadingMode mode, CancellationToken cancellationToken) =>
        PutAsync($"books/{bookId}/reading/mode", new ChangeReadingModeRequest(mode), cancellationToken);

    public Task ChangeDefaultReadingModeAsync(ReadingMode mode, CancellationToken cancellationToken) =>
        PutAsync("me/reading-mode", new ChangeReadingModeRequest(mode), cancellationToken);

    public Task PostReactionAsync(Guid bookId, int chapter, PostReactionRequest request, CancellationToken cancellationToken) =>
        PostAsync($"books/{bookId}/chapters/{chapter}/reactions", request, cancellationToken);

    public async Task PutVoiceReactionAsync(
        Guid bookId,
        int chapter,
        Guid reactionId,
        ReactionVisibility visibility,
        Stream recording,
        CancellationToken cancellationToken)
    {
        using var content = new StreamContent(recording);
        content.Headers.ContentType = new MediaTypeHeaderValue(VoiceRecordings.ContentType);
        var visibilityName = visibility == ReactionVisibility.Friends ? "friends" : "private";

        using var response = await httpClient.PutAsync(
            $"books/{bookId}/chapters/{chapter}/voice-reactions/{reactionId}?visibility={visibilityName}",
            content,
            cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
    }

    public async Task DownloadVoiceAsync(Guid reactionId, Stream destination, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(
            $"reactions/{reactionId}/voice",
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
        await response.Content.CopyToAsync(destination, cancellationToken);
    }

    public async Task MarkVoiceListenedAsync(Guid reactionId, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PutAsync($"reactions/{reactionId}/listened", content: null, cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
    }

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

    private async Task PutAsync(string uri, object body, CancellationToken cancellationToken)
    {
        using var response = await httpClient.PutAsJsonAsync(uri, body, cancellationToken);
        await response.EnsureSuccessAsync(cancellationToken);
    }
}
