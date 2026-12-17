using System.Net;
using SharedBook.Contracts.Authentication;
using SharedBook.Contracts.Books;
using SharedBook.Contracts.Friends;
using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Contracts.Users;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Session;

namespace SharedBook.Mobile.Core.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    public static CancellationToken Cancellation => TestContext.Current.CancellationToken;
}

/// <summary>Une horloge qu'on avance à la main.</summary>
internal sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;
}

internal sealed class InMemorySessionStore : ISessionStore
{
    public StoredSession? Session { get; set; }

    public Task<StoredSession?> LoadAsync() => Task.FromResult(Session);

    public Task SaveAsync(StoredSession session)
    {
        Session = session;
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        Session = null;
        return Task.CompletedTask;
    }
}

/// <summary>Un faux serveur de connexion : il compte les renouvellements, et peut les refuser.</summary>
internal sealed class FakeAuthApi(TimeProvider timeProvider) : IAuthApiClient
{
    private int _refreshCount;

    public int RefreshCount => _refreshCount;

    public bool RejectRefresh { get; set; }

    public Task<AuthTokensResponse> SignInForDevelopmentAsync(string displayName, CancellationToken cancellationToken) =>
        Task.FromResult(NewTokens());

    public async Task<AuthTokensResponse> RefreshAsync(string refreshToken, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _refreshCount);
        await Task.Delay(50, cancellationToken); // un aller-retour réseau : laisse aux autres appels le temps d'arriver
        return RejectRefresh
            ? throw new ApiException(HttpStatusCode.Unauthorized, "Session fermée.")
            : NewTokens();
    }

    public Task SignOutAsync(string refreshToken, CancellationToken cancellationToken) => Task.CompletedTask;

    private AuthTokensResponse NewTokens()
    {
        var now = timeProvider.GetUtcNow();
        return new AuthTokensResponse($"access-{Guid.NewGuid()}", now.AddMinutes(15), $"refresh-{Guid.NewGuid()}", now.AddDays(60));
    }
}

internal sealed class FakeNavigator : INavigator
{
    public List<string> Visited { get; } = [];

    public IDictionary<string, object>? LastParameters { get; private set; }

    public Task GoToAsync(string route, IDictionary<string, object>? parameters = null)
    {
        Visited.Add(route);
        LastParameters = parameters;
        return Task.CompletedTask;
    }

    public Task ReplaceWithAsync(string route, IDictionary<string, object>? parameters = null) => GoToAsync(route, parameters);

    public Task GoBackAsync() => GoToAsync("back");

    public Task ShowHomeAsync() => GoToAsync("home");

    public Task ShowSignInAsync() => GoToAsync("signin");
}

/// <summary>Un faux client d'API : on lui donne la lecture à renvoyer, il garde les réactions publiées.</summary>
internal sealed class FakeApiClient : IApiClient
{
    public ReadingResponse Reading { get; set; } = new(Guid.NewGuid(), 7, 8, TestData.Now, null);

    public List<(int Chapter, PostReactionRequest Request)> PostedReactions { get; } = [];

    public Task<ReadingResponse> GetReadingAsync(Guid bookId, CancellationToken cancellationToken) => Task.FromResult(Reading);

    public Task PostReactionAsync(Guid bookId, int chapter, PostReactionRequest request, CancellationToken cancellationToken)
    {
        PostedReactions.Add((chapter, request));
        return Task.CompletedTask;
    }

    public Task<CurrentUserResponse> GetMeAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<IReadOnlyList<MyReadingResponse>> GetMyReadingsAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<BookResponse> GetBookAsync(Guid bookId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task StartReadingAsync(Guid bookId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task FinishChapterAsync(Guid bookId, int chapter, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task FinishBookAsync(Guid bookId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<IReadOnlyList<ReactionResponse>> GetChapterReactionsAsync(Guid bookId, int chapter, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<IReadOnlyList<CatalogBookResponse>> SearchBooksAsync(string text, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<BookResponse> AddBookAsync(string isbn, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<FriendsResponse> GetFriendsAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<SentFriendRequestResponse> SendFriendRequestAsync(string friendCode, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task AcceptFriendRequestAsync(Guid requesterId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task RemoveFriendAsync(Guid userId, CancellationToken cancellationToken) => throw new NotImplementedException();
}
