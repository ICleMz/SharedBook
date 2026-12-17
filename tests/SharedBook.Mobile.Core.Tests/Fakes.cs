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
using SharedBook.Mobile.Core.Voices;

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

    /// <summary>Les connexions demandées à l'API, dans l'ordre : fournisseur, jeton d'identité, nom transmis.</summary>
    public List<(string Provider, string IdToken, string? DisplayName)> SignIns { get; } = [];

    public Task<AuthTokensResponse> SignInForDevelopmentAsync(string displayName, CancellationToken cancellationToken)
    {
        SignIns.Add(("dev", string.Empty, displayName));
        return Task.FromResult(NewTokens());
    }

    public Task<AuthTokensResponse> SignInWithGoogleAsync(string idToken, CancellationToken cancellationToken)
    {
        SignIns.Add(("google", idToken, null));
        return Task.FromResult(NewTokens());
    }

    public Task<AuthTokensResponse> SignInWithAppleAsync(string idToken, string? displayName, CancellationToken cancellationToken)
    {
        SignIns.Add(("apple", idToken, displayName));
        return Task.FromResult(NewTokens());
    }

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

/// <summary>
/// Un faux « Se connecter avec Google / Apple » : il propose les fournisseurs qu'on lui dit, et remet l'identifiant
/// qu'on lui donne (null : la personne a fermé la fenêtre), ou échoue avec l'erreur qu'on lui donne.
/// </summary>
internal sealed class FakeExternalSignIn : IExternalSignIn
{
    public HashSet<ExternalProvider> Available { get; } = [ExternalProvider.Google, ExternalProvider.Apple];

    public ExternalCredential? Credential { get; set; } = new("id-token", null);

    public Exception? Failure { get; set; }

    public bool IsAvailable(ExternalProvider provider) => Available.Contains(provider);

    public Task<ExternalCredential?> SignInAsync(ExternalProvider provider, CancellationToken cancellationToken) =>
        Failure is null ? Task.FromResult(Credential) : Task.FromException<ExternalCredential?>(Failure);
}

/// <summary>Une fausse boîte de dialogue : elle répond ce qu'on lui dit, et retient qu'on l'a ouverte.</summary>
internal sealed class FakeDialogService : IDialogService
{
    public bool Answer { get; set; } = true;

    public int ConfirmCount { get; private set; }

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        ConfirmCount++;
        return Task.FromResult(Answer);
    }

    /// <summary>Les titres des messages affichés, dans l'ordre.</summary>
    public List<string> Alerts { get; } = [];

    public Task AlertAsync(string title, string message, string close)
    {
        Alerts.Add(title);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Un faux client d'API : on lui donne la lecture, le livre et les réactions à renvoyer ;
/// il retient ce que l'app lui a demandé de changer.
/// </summary>
internal sealed class FakeApiClient : IApiClient
{
    public ReadingResponse Reading { get; set; } = new(Guid.NewGuid(), 7, 8, TestData.Now, null, ReadingMode.Landmarks);

    public BookResponse Book { get; set; } = new(Guid.NewGuid(), "Les Misérables", ["Victor Hugo"], [], null, null);

    /// <summary>Ce que l'API renverrait pour « ce qui t'attend » : c'est elle qui filtre selon le mode.</summary>
    public List<UpcomingReactionResponse> Upcoming { get; } = [];

    public List<ReactionResponse> Reactions { get; } = [];

    public List<(int Chapter, PostReactionRequest Request)> PostedReactions { get; } = [];

    public List<int> FinishedChapters { get; } = [];

    public List<ReadingMode> ModeChanges { get; } = [];

    public int UpcomingRequests { get; private set; }

    public (int From, int To)? LastRange { get; private set; }

    public Task<ReadingResponse> GetReadingAsync(Guid bookId, CancellationToken cancellationToken) => Task.FromResult(Reading);

    /// <summary>Ce qui arrive en ouvrant un livre : rien (il s'affiche), ou cette erreur (pas de réseau…).</summary>
    public Exception? BookFailure { get; set; }

    public Task<BookResponse> GetBookAsync(Guid bookId, CancellationToken cancellationToken) =>
        BookFailure is null ? Task.FromResult(Book) : Task.FromException<BookResponse>(BookFailure);

    public Task<IReadOnlyList<UpcomingReactionResponse>> GetUpcomingReactionsAsync(Guid bookId, CancellationToken cancellationToken)
    {
        UpcomingRequests++;
        return Task.FromResult<IReadOnlyList<UpcomingReactionResponse>>(Upcoming);
    }

    public Task<IReadOnlyList<ReactionResponse>> GetChapterReactionsAsync(Guid bookId, int chapter, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReactionResponse>>([.. Reactions.Where(reaction => reaction.Chapter == chapter)]);

    public Task<IReadOnlyList<ReactionResponse>> GetReactionsAsync(Guid bookId, int fromChapter, int toChapter, CancellationToken cancellationToken)
    {
        LastRange = (fromChapter, toChapter);
        return Task.FromResult<IReadOnlyList<ReactionResponse>>(
            [.. Reactions.Where(reaction => reaction.Chapter >= fromChapter && reaction.Chapter <= toChapter)]);
    }

    public Task ChangeReadingModeAsync(Guid bookId, ReadingMode mode, CancellationToken cancellationToken)
    {
        ModeChanges.Add(mode);
        Reading = Reading with { Mode = mode };
        return Task.CompletedTask;
    }

    public Task ChangeDefaultReadingModeAsync(ReadingMode mode, CancellationToken cancellationToken)
    {
        ModeChanges.Add(mode);
        return Task.CompletedTask;
    }

    public Task FinishChapterAsync(Guid bookId, int chapter, CancellationToken cancellationToken)
    {
        FinishedChapters.Add(chapter);
        return Task.CompletedTask;
    }

    public Task PostReactionAsync(Guid bookId, int chapter, PostReactionRequest request, CancellationToken cancellationToken)
    {
        PostedReactions.Add((chapter, request));
        return Task.CompletedTask;
    }

    public CurrentUserResponse Me { get; set; } = new(Guid.NewGuid(), "Léa", "K7QM-4XPA", ReadingMode.Landmarks);

    public Task<CurrentUserResponse> GetMeAsync(CancellationToken cancellationToken) => Task.FromResult(Me);

    public Task<IReadOnlyList<MyReadingResponse>> GetMyReadingsAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public List<(Guid BookId, bool AlreadyRead)> StartedReadings { get; } = [];

    public Task StartReadingAsync(Guid bookId, bool alreadyRead, CancellationToken cancellationToken)
    {
        StartedReadings.Add((bookId, alreadyRead));
        return Task.CompletedTask;
    }

    /// <summary>Ce que l'API renverrait pour les notes du livre.</summary>
    public BookRatingsResponse BookRatings { get; set; } = new(0, null, null, []);

    public List<int> GivenRatings { get; } = [];

    public Task RateBookAsync(Guid bookId, int stars, CancellationToken cancellationToken)
    {
        GivenRatings.Add(stars);
        return Task.CompletedTask;
    }

    public Task<BookRatingsResponse> GetBookRatingsAsync(Guid bookId, CancellationToken cancellationToken) =>
        Task.FromResult(BookRatings);

    public Task FinishBookAsync(Guid bookId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<IReadOnlyList<CatalogBookResponse>> SearchBooksAsync(string text, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public List<string> AddedIsbns { get; } = [];

    public Task<BookResponse> AddBookAsync(string isbn, CancellationToken cancellationToken)
    {
        AddedIsbns.Add(isbn);
        return Task.FromResult(Book with { Isbns = [isbn] });
    }

    public Task<FriendsResponse> GetFriendsAsync(CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task<SentFriendRequestResponse> SendFriendRequestAsync(string friendCode, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task AcceptFriendRequestAsync(Guid requesterId, CancellationToken cancellationToken) => throw new NotImplementedException();

    public Task RemoveFriendAsync(Guid userId, CancellationToken cancellationToken) => throw new NotImplementedException();

    /// <summary>Les vocaux reçus par la fausse API, dans l'ordre.</summary>
    public List<(Guid BookId, int Chapter, Guid ReactionId, ReactionVisibility Visibility, byte[] Recording)> PostedVoices { get; } = [];

    /// <summary>Ce qui arrive à l'envoi d'un vocal : rien (accepté), ou cette erreur (pas de réseau, refus…).</summary>
    public Exception? VoiceFailure { get; set; }

    public async Task PutVoiceReactionAsync(
        Guid bookId,
        int chapter,
        Guid reactionId,
        ReactionVisibility visibility,
        Stream recording,
        CancellationToken cancellationToken)
    {
        if (VoiceFailure is not null)
        {
            throw VoiceFailure;
        }

        using var copy = new MemoryStream();
        await recording.CopyToAsync(copy, cancellationToken);
        PostedVoices.Add((bookId, chapter, reactionId, visibility, copy.ToArray()));
    }

    /// <summary>Les fichiers des vocaux publiés, par réaction.</summary>
    public Dictionary<Guid, byte[]> VoiceFiles { get; } = [];

    public int VoiceDownloads { get; private set; }

    public Task DownloadVoiceAsync(Guid reactionId, Stream destination, CancellationToken cancellationToken)
    {
        if (VoiceFailure is not null)
        {
            throw VoiceFailure;
        }

        VoiceDownloads++;
        return destination.WriteAsync(VoiceFiles[reactionId], cancellationToken).AsTask();
    }

    public List<Guid> ListenedVoices { get; } = [];

    public Task MarkVoiceListenedAsync(Guid reactionId, CancellationToken cancellationToken)
    {
        ListenedVoices.Add(reactionId);
        return Task.CompletedTask;
    }
}

/// <summary>Un faux micro : il « enregistre » quelques octets dans le fichier demandé.</summary>
internal sealed class FakeVoiceRecorder : IVoiceRecorder
{
    public static readonly byte[] Sound = [0x21, 0x21, 0x21, 0x21];

    public bool PermissionGranted { get; set; } = true;

    public bool IsRecording { get; private set; }

    public string? FilePath { get; private set; }

    public Task<bool> RequestPermissionAsync() => Task.FromResult(PermissionGranted);

    public Task StartAsync(string filePath)
    {
        FilePath = filePath;
        IsRecording = true;
        File.WriteAllBytes(filePath, Sound);
        return Task.CompletedTask;
    }

    public Task StopAsync()
    {
        IsRecording = false;
        return Task.CompletedTask;
    }
}

/// <summary>Un faux haut-parleur : il retient les fichiers ouverts, et chaque écoute se termine quand le test le décide.</summary>
internal sealed class FakeAudioOutput : IAudioOutput
{
    public List<FakePlayback> Opened { get; } = [];

    public Task<IAudioPlayback> OpenAsync(string filePath)
    {
        var playback = new FakePlayback(filePath, File.ReadAllBytes(filePath));
        Opened.Add(playback);
        return Task.FromResult<IAudioPlayback>(playback);
    }
}

internal sealed class FakePlayback(string filePath, byte[] content) : IAudioPlayback
{
    public string FilePath => filePath;

    public byte[] Content => content;

    public TimeSpan Position { get; set; }

    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(30);

    public bool IsPlaying { get; private set; }

    public bool IsDisposed { get; private set; }

    public event EventHandler? Ended;

    public void Play() => IsPlaying = true;

    public void Pause() => IsPlaying = false;

    /// <summary>La lecture arrive au bout.</summary>
    public void Finish()
    {
        IsPlaying = false;
        Ended?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        IsPlaying = false;
        IsDisposed = true;
    }
}

/// <summary>Des dossiers de l'app à usage unique, effacés à la fin du test.</summary>
internal sealed class TemporaryAppFolders : IAppFolders, IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "sharedbook-tests", Guid.NewGuid().ToString("N"));

    public string Data => Path.Combine(_root, "data");

    public string Cache => Path.Combine(_root, "cache");

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}

/// <summary>
/// Le nécessaire des vocaux : faux micro, faux haut-parleur et dossiers temporaires, autour du vrai lecteur
/// et de la vraie file d'attente.
/// </summary>
internal sealed class TestVoices : IDisposable
{
    public TestVoices(FakeApiClient api, TimeProvider timeProvider)
    {
        Player = new VoicePlayer(Output, api, Folders, timeProvider);
        Outbox = new VoiceOutbox(Folders, api);
    }

    public FakeVoiceRecorder Recorder { get; } = new();

    public FakeAudioOutput Output { get; } = new();

    public TemporaryAppFolders Folders { get; } = new();

    public VoicePlayer Player { get; }

    public VoiceOutbox Outbox { get; }

    /// <summary>Un enregistrement prêt à être mis dans la file d'attente.</summary>
    public string Record()
    {
        Directory.CreateDirectory(Folders.Cache);
        var path = Path.Combine(Folders.Cache, $"{Guid.NewGuid():N}.m4a");
        File.WriteAllBytes(path, FakeVoiceRecorder.Sound);
        return path;
    }

    public void Dispose()
    {
        Player.Stop();
        Outbox.Dispose();
        Folders.Dispose();
    }
}
