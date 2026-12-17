using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>L'écran d'un livre : où j'en suis, « J'ai fini le chapitre », et les réactions du dernier chapitre terminé.</summary>
public sealed partial class BookViewModel(IApiClient api, INavigator navigator, TimeProvider timeProvider)
    : ViewModelBase, IReceivesParameters
{
    private Guid _bookId;

    public ObservableCollection<ReactionCard> LastChapterReactions { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Authors { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Summary { get; set; }

    [ObservableProperty]
    public partial string CoverColor { get; set; } = "#2D4A7A";

    [ObservableProperty]
    public partial int CurrentChapter { get; set; }

    [ObservableProperty]
    public partial bool IsFinished { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FinishChapterText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? LastChapterTitle { get; set; }

    public void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.BookIdParameter, out var value) && value is Guid bookId)
        {
            _bookId = bookId;
        }
    }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var book = await api.GetBookAsync(_bookId, CancellationToken.None);
        var reading = await api.GetReadingAsync(_bookId, CancellationToken.None);

        Title = book.Title;
        Authors = string.Join(", ", book.Authors);
        Summary = book.Summary;
        CoverColor = Covers.ColorFor(book.Title);
        CurrentChapter = reading.CurrentChapter;
        IsFinished = reading.FinishedAt is not null;
        StatusText = IsFinished ? "Tu as terminé ce livre" : $"Tu lis le chapitre {reading.CurrentChapter}";
        FinishChapterText = $"J'ai fini le chapitre {reading.CurrentChapter}";

        LastChapterReactions.Clear();
        LastChapterTitle = null;
        if (reading.LastFinishedChapter >= 1)
        {
            var reactions = await api.GetChapterReactionsAsync(_bookId, reading.LastFinishedChapter, CancellationToken.None);
            var now = timeProvider.GetUtcNow();
            foreach (var reaction in reactions)
            {
                LastChapterReactions.Add(ReactionCard.From(reaction, now));
            }

            LastChapterTitle = reactions.Count switch
            {
                0 => $"Chapitre {reading.LastFinishedChapter} · pas encore de réaction",
                1 => $"Chapitre {reading.LastFinishedChapter} · 1 réaction",
                _ => $"Chapitre {reading.LastFinishedChapter} · {reactions.Count} réactions",
            };
        }
    });

    /// <summary>Le moment magique : on enregistre la progression, puis on découvre les réactions du chapitre.</summary>
    [RelayCommand]
    private Task FinishChapterAsync() => RunAsync(async () =>
    {
        var finishedChapter = CurrentChapter;
        await api.FinishChapterAsync(_bookId, finishedChapter, CancellationToken.None);
        await navigator.GoToAsync(Routes.Revelation, new Dictionary<string, object>
        {
            [Routes.BookIdParameter] = _bookId,
            [Routes.ChapterParameter] = finishedChapter,
        });
    });

    [RelayCommand]
    private Task ReactAsync() =>
        navigator.GoToAsync(Routes.React, new Dictionary<string, object> { [Routes.BookIdParameter] = _bookId });

    [RelayCommand]
    private async Task FinishBookAsync()
    {
        await RunAsync(() => api.FinishBookAsync(_bookId, CancellationToken.None));
        await LoadAsync();
    }
}
