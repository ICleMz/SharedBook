using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.ViewModels;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

public sealed class RevelationViewModelTests
{
    private readonly FakeApiClient _api = new();
    private readonly RevelationViewModel _viewModel;
    private readonly Guid _bookId = Guid.NewGuid();

    public RevelationViewModelTests() =>
        _viewModel = new RevelationViewModel(_api, new FakeNavigator(), new TestVoices(_api, TimeProvider.System).Player, new ManualTimeProvider(Now));

    [Fact]
    public async Task OneChapter_ShowsItsReactions_WithoutRepeatingTheChapter()
    {
        _api.Reactions.Add(Reaction(chapter: 8, "Manon"));
        _viewModel.Receive(new Dictionary<string, object> { [Routes.BookIdParameter] = _bookId, [Routes.ChapterParameter] = 8 });

        await _viewModel.LoadAsync();

        Assert.Equal((8, 8), _api.LastRange);
        Assert.Equal("Chapitre 8 terminé", _viewModel.Title);
        Assert.False(Assert.Single(_viewModel.Reactions).HasChapterLabel);
    }

    [Fact]
    public async Task LongSession_ShowsEverythingItUnlocked_ChapterByChapter()
    {
        _api.Reactions.Add(Reaction(chapter: 9, "Manon"));
        _api.Reactions.Add(Reaction(chapter: 11, "Chloé"));
        _viewModel.Receive(new Dictionary<string, object>
        {
            [Routes.BookIdParameter] = _bookId,
            [Routes.FromChapterParameter] = 8,
            [Routes.ChapterParameter] = 12,
        });

        await _viewModel.LoadAsync();

        Assert.Equal((8, 12), _api.LastRange);
        Assert.Equal("Chapitres 8 à 12 terminés", _viewModel.Title);
        Assert.Equal(["Chapitre 9", "Chapitre 11"], _viewModel.Reactions.Select(card => card.ChapterLabel));
    }

    [Fact]
    public async Task OwnReactions_AreNotARevelation()
    {
        _api.Reactions.Add(Reaction(chapter: 8, "Léa", authorId: _api.Me.Id));
        _viewModel.Receive(new Dictionary<string, object> { [Routes.BookIdParameter] = _bookId, [Routes.ChapterParameter] = 8 });

        await _viewModel.LoadAsync();

        Assert.Empty(_viewModel.Reactions);
        Assert.Equal("Personne n'a encore réagi à ce chapitre", _viewModel.Headline);
    }

    private static ReactionResponse Reaction(int chapter, string author, Guid? authorId = null) =>
        new(Guid.NewGuid(), chapter, authorId ?? Guid.NewGuid(), author, new EmotionReactionContent(Emotion.Shock), ReactionVisibility.Friends, Now.AddDays(-3));
}
