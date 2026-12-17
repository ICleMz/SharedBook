using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Le moment magique : le chapitre est terminé, les réactions des amis apparaissent.</summary>
public sealed partial class RevelationViewModel(IApiClient api, INavigator navigator, TimeProvider timeProvider)
    : ViewModelBase, IReceivesParameters
{
    private Guid _bookId;
    private int _chapter;

    public ObservableCollection<ReactionCard> Reactions { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Headline { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Subtitle { get; set; } = string.Empty;

    public void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.BookIdParameter, out var bookId) && bookId is Guid id)
        {
            _bookId = id;
        }

        if (parameters.TryGetValue(Routes.ChapterParameter, out var chapter) && chapter is int number)
        {
            _chapter = number;
        }
    }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var reactions = await api.GetChapterReactionsAsync(_bookId, _chapter, CancellationToken.None);
        var now = timeProvider.GetUtcNow();

        Reactions.Clear();
        foreach (var reaction in reactions)
        {
            Reactions.Add(ReactionCard.From(reaction, now));
        }

        Title = $"Chapitre {_chapter} terminé";
        if (reactions.Count == 0)
        {
            Headline = "Personne n'a encore réagi à ce chapitre";
            Subtitle = "Ta réaction attendra tes amis ici, jusqu'à ce qu'ils y arrivent.";
        }
        else
        {
            Headline = "Voilà ce que tes amis ont ressenti";
            Subtitle = "Leurs réactions t'attendaient à ce chapitre.";
        }
    });

    [RelayCommand]
    private Task ReactAsync() =>
        navigator.GoToAsync(Routes.React, new Dictionary<string, object>
        {
            [Routes.BookIdParameter] = _bookId,
            [Routes.ChapterParameter] = _chapter,
        });

    [RelayCommand]
    private Task ContinueAsync() => navigator.GoBackAsync();
}
