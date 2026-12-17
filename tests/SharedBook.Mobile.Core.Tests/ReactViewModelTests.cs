using SharedBook.Contracts.Reactions;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.ViewModels;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

public sealed partial class ReactViewModelTests : IDisposable
{
    private readonly FakeApiClient _api = new();
    private readonly FakeNavigator _navigator = new();
    private readonly FakeDialogService _dialogs = new();
    private readonly ManualTimeProvider _time = new(Now);
    private readonly TestVoices _voices;
    private readonly ReactViewModel _viewModel;
    private readonly Guid _bookId = Guid.NewGuid();

    public ReactViewModelTests()
    {
        _voices = new TestVoices(_api, _time);
        _viewModel = new ReactViewModel(
            _api, _navigator, _dialogs, _voices.Recorder, _voices.Player, _voices.Outbox, _voices.Folders, _time);
        _viewModel.Receive(new Dictionary<string, object> { [Routes.BookIdParameter] = _bookId });
    }

    public void Dispose() => _voices.Dispose();

    [Fact]
    public async Task Load_OffersTheLastFinishedAndTheCurrentChapter()
    {
        _api.Reading = new ReadingResponse(Guid.NewGuid(), LastFinishedChapter: 7, CurrentChapter: 8, Now, FinishedAt: null, ReadingMode.Landmarks);

        await _viewModel.LoadAsync();

        Assert.Equal([7, 8], _viewModel.Chapters.Select(chapter => chapter.Number));
        Assert.True(_viewModel.Chapters[1].IsSelected);
    }

    [Fact]
    public async Task Load_ChapterChosenOnTheRevelationScreen_IsPreselected()
    {
        _viewModel.Receive(new Dictionary<string, object> { [Routes.BookIdParameter] = Guid.NewGuid(), [Routes.ChapterParameter] = 7 });

        await _viewModel.LoadAsync();

        Assert.Equal(7, _viewModel.Chapters.Single(chapter => chapter.IsSelected).Number);
    }

    [Fact]
    public async Task Publish_SendsTheChosenEmotionToTheChosenChapter()
    {
        await _viewModel.LoadAsync();
        _viewModel.SelectChapterCommand.Execute(_viewModel.Chapters[0]);
        _viewModel.SelectEmotionCommand.Execute(_viewModel.EmotionOptions.Single(option => option.Emotion == Emotion.Shock));
        _viewModel.KeepPrivateCommand.Execute(null);

        await _viewModel.PublishCommand.ExecuteAsync(null);

        var (chapter, request) = Assert.Single(_api.PostedReactions);
        Assert.Equal(7, chapter);
        Assert.Equal(new EmotionReactionContent(Emotion.Shock), request.Content);
        Assert.Equal(ReactionVisibility.Private, request.Visibility);
        Assert.Equal(["back"], _navigator.Visited);
    }

    [Fact]
    public async Task Publish_WithoutEmotion_AsksForOne()
    {
        await _viewModel.LoadAsync();

        await _viewModel.PublishCommand.ExecuteAsync(null);

        Assert.Empty(_api.PostedReactions);
        Assert.Equal("Choisis une émotion.", _viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Publish_Text_IsTrimmed()
    {
        await _viewModel.LoadAsync();
        _viewModel.ShowTextCommand.Execute(null);
        _viewModel.Text = "  Quel chapitre !  ";

        await _viewModel.PublishCommand.ExecuteAsync(null);

        Assert.Equal(new TextReactionContent("Quel chapitre !"), Assert.Single(_api.PostedReactions).Request.Content);
    }
}
