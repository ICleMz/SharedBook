using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.ViewModels;
using SharedBook.Mobile.Core.Voices;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>L'écran d'un livre : ce qui attend le lecteur selon son mode, et la fin d'une longue session.</summary>
public sealed class BookViewModelTests : IDisposable
{
    private readonly FakeApiClient _api = new();
    private readonly FakeNavigator _navigator = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly TestVoices _voices;
    private readonly BookViewModel _viewModel;

    // Léa lit le chapitre 8 (elle a terminé le 7).
    public BookViewModelTests()
    {
        var timeProvider = new ManualTimeProvider(Now);
        _voices = new TestVoices(_api, timeProvider);
        _viewModel = new BookViewModel(_api, _navigator, _dialogs, _voices.Player, _voices.Outbox, timeProvider);
    }

    public void Dispose() => _voices.Dispose();

    [Fact]
    public async Task Landmarks_AnnounceTheNextStop_ThenTheLaterChapters()
    {
        _api.Upcoming.Add(Landmark(chapter: 9, "Manon", isVoice: true));
        _api.Upcoming.Add(Landmark(chapter: 12, "Chloé"));
        _api.Upcoming.Add(Landmark(chapter: 12, "Manon"));

        await _viewModel.LoadAsync();

        Assert.Equal("Fin du chapitre 9 : Manon y a laissé un vocal.", _viewModel.NextStop);
        var later = Assert.Single(_viewModel.LaterLandmarks);
        Assert.Equal(new LandmarkItem("Chapitre 12", "Chloé, Manon"), later);
        Assert.Empty(_viewModel.UpcomingReactions);
    }

    [Fact]
    public async Task Surprise_DoesNotEvenAskWhatIsAhead()
    {
        _api.Reading = _api.Reading with { Mode = ReadingMode.Surprise };

        await _viewModel.LoadAsync();

        Assert.Equal(0, _api.UpcomingRequests);
        Assert.Null(_viewModel.NextStop);
        Assert.NotNull(_viewModel.AheadMessage);
        Assert.True(_viewModel.ModeOptions.Single(option => option.Mode == ReadingMode.Surprise).IsSelected);
    }

    [Fact]
    public async Task SwitchingToEverything_AsksFirst_AndChangesNothingIfRefused()
    {
        await _viewModel.LoadAsync();
        _dialogs.Answer = false;

        await _viewModel.SelectModeCommand.ExecuteAsync(Option(ReadingMode.Everything));

        Assert.Equal(1, _dialogs.ConfirmCount);
        Assert.Empty(_api.ModeChanges);
        Assert.Equal(ReadingMode.Landmarks, _viewModel.Mode);
    }

    [Fact]
    public async Task SwitchingToEverything_OnceConfirmed_ShowsWhatFriendsSaid()
    {
        await _viewModel.LoadAsync();
        _api.Upcoming.Add(new UpcomingReactionResponse(Guid.NewGuid(), 9, "Manon", false, new TextReactionContent("Non !"), Now.AddDays(-2)));

        await _viewModel.SelectModeCommand.ExecuteAsync(Option(ReadingMode.Everything));

        Assert.Equal([ReadingMode.Everything], _api.ModeChanges);
        Assert.Equal(ReadingMode.Everything, _viewModel.Mode);
        var card = Assert.Single(_viewModel.UpcomingReactions);
        Assert.Equal("Non !", card.Text);
        Assert.Equal("Chapitre 9", card.ChapterLabel);
        Assert.Null(_viewModel.NextStop);
    }

    [Fact]
    public async Task SwitchingToAQuieterMode_NeedsNoConfirmation()
    {
        await _viewModel.LoadAsync();

        await _viewModel.SelectModeCommand.ExecuteAsync(Option(ReadingMode.Surprise));

        Assert.Equal(0, _dialogs.ConfirmCount);
        Assert.Equal([ReadingMode.Surprise], _api.ModeChanges);
    }

    [Fact]
    public async Task LongSession_FinishesEveryChapterRead_AndRevealsThemAll()
    {
        await _viewModel.LoadAsync();
        Assert.False(_viewModel.DecreaseTargetCommand.CanExecute(null)); // jamais en dessous du chapitre en cours

        _viewModel.IncreaseTargetCommand.Execute(null);
        _viewModel.IncreaseTargetCommand.Execute(null);
        Assert.Equal("J'ai fini les chapitres 8 à 10", _viewModel.FinishChapterText);

        await _viewModel.FinishChapterCommand.ExecuteAsync(null);

        Assert.Equal([10], _api.FinishedChapters);
        Assert.Equal(Routes.Revelation, Assert.Single(_navigator.Visited));
        Assert.Equal(8, _navigator.LastParameters![Routes.FromChapterParameter]);
        Assert.Equal(10, _navigator.LastParameters[Routes.ChapterParameter]);
    }

    [Fact]
    public async Task FinishChapter_SendsTheWaitingVoicesOfThisBookFirst()
    {
        var bookId = ShowBook();
        await _voices.Outbox.EnqueueAsync(WaitingVoice(bookId), _voices.Record());
        _api.VoiceFailure = new HttpRequestException("Pas de réseau");
        await _viewModel.LoadAsync();
        Assert.Equal("1 vocal attend le réseau pour partir.", _viewModel.PendingVoicesText);

        _api.VoiceFailure = null;
        await _viewModel.FinishChapterCommand.ExecuteAsync(null);

        Assert.Single(_api.PostedVoices);
        Assert.Equal([8], _api.FinishedChapters);
        Assert.Null(_viewModel.PendingVoicesText);
    }

    [Fact]
    public async Task Load_WithoutNetwork_StillAnnouncesTheWaitingVoices()
    {
        var bookId = ShowBook();
        await _voices.Outbox.EnqueueAsync(WaitingVoice(bookId), _voices.Record());
        _api.BookFailure = new HttpRequestException("Pas de réseau");

        await _viewModel.LoadAsync();

        Assert.Equal("Impossible de joindre SharedBook. Vérifie ta connexion.", _viewModel.ErrorMessage);
        Assert.Equal("1 vocal attend le réseau pour partir.", _viewModel.PendingVoicesText);
    }

    [Fact]
    public async Task FinishChapter_VoiceStillWaitingForTheNetwork_DoesNotMoveOn()
    {
        var bookId = ShowBook();
        await _voices.Outbox.EnqueueAsync(WaitingVoice(bookId), _voices.Record());
        _api.VoiceFailure = new HttpRequestException("Pas de réseau");

        await _viewModel.FinishChapterCommand.ExecuteAsync(null);

        // Il serait refusé une fois le chapitre 8 derrière : il doit partir avant.
        Assert.Empty(_api.FinishedChapters);
        Assert.Empty(_navigator.Visited);
        Assert.Contains("vocal", _viewModel.ErrorMessage, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Load_AFriendsVoice_ComesWithItsPlayerAndItsBadge()
    {
        var voiceId = Guid.NewGuid();
        _api.Reactions.Add(new ReactionResponse(
            voiceId, 7, Guid.NewGuid(), "Manon", new VoiceReactionContent(42_000), ReactionVisibility.Friends, Now, IsUnheard: true));

        await _viewModel.LoadAsync();

        var voice = Assert.Single(_viewModel.LastChapterReactions).Voice;
        Assert.NotNull(voice);
        Assert.Equal(voiceId, voice.ReactionId);
        Assert.Equal("0:42", voice.DurationText);
        Assert.True(voice.IsUnheard);
    }

    private Guid ShowBook()
    {
        var bookId = Guid.NewGuid();
        _viewModel.Receive(new Dictionary<string, object> { [Routes.BookIdParameter] = bookId });
        return bookId;
    }

    private PendingVoice WaitingVoice(Guid bookId) =>
        new(Guid.CreateVersion7(), _api.Me.Id, bookId, Chapter: 8, ReactionVisibility.Friends, Now);

    private ReadingModeOption Option(ReadingMode mode) => _viewModel.ModeOptions.Single(option => option.Mode == mode);

    private static UpcomingReactionResponse Landmark(int chapter, string author, bool isVoice = false) =>
        new(Guid.NewGuid(), chapter, author, isVoice, Content: null, CreatedAt: null);
}
