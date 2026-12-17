using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Voices;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>
/// Le moment magique : le chapitre est terminé, les réactions des amis apparaissent.
/// Après une longue session (plusieurs chapitres d'un coup), on montre tout ce qu'elle a débloqué, chapitre par chapitre.
/// </summary>
public sealed partial class RevelationViewModel(IApiClient api, INavigator navigator, VoicePlayer voices, TimeProvider timeProvider)
    : ViewModelBase, IReceivesParameters
{
    private Guid _bookId;
    private int _fromChapter;
    private int _toChapter;

    public ObservableCollection<ReactionCard> Reactions { get; } = [];

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Headline { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Subtitle { get; set; } = string.Empty;

    private bool IsSession => _fromChapter < _toChapter;

    public void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.BookIdParameter, out var bookId) && bookId is Guid id)
        {
            _bookId = id;
        }

        if (parameters.TryGetValue(Routes.ChapterParameter, out var chapter) && chapter is int number)
        {
            _toChapter = number;
        }

        _fromChapter = parameters.TryGetValue(Routes.FromChapterParameter, out var from) && from is int first
            ? Math.Min(first, _toChapter)
            : _toChapter;
    }

    public Task LoadAsync() => RunAsync(async () =>
    {
        // La révélation, ce sont les réactions des amis : les siennes, on sait déjà ce qu'elles disent.
        var me = await api.GetMeAsync(CancellationToken.None);
        var reactions = (await api.GetReactionsAsync(_bookId, _fromChapter, _toChapter, CancellationToken.None))
            .Where(reaction => reaction.AuthorId != me.Id)
            .ToList();
        var now = timeProvider.GetUtcNow();

        Reactions.Clear();
        foreach (var reaction in reactions)
        {
            Reactions.Add(ReactionCard.From(reaction, now, voices, showChapter: IsSession));
        }

        Title = IsSession ? $"Chapitres {_fromChapter} à {_toChapter} terminés" : $"Chapitre {_toChapter} terminé";
        if (reactions.Count == 0)
        {
            Headline = IsSession ? "Personne n'a encore réagi à ces chapitres" : "Personne n'a encore réagi à ce chapitre";
            Subtitle = "Ta réaction attendra tes amis ici, jusqu'à ce qu'ils y arrivent.";
        }
        else
        {
            Headline = "Voilà ce que tes amis ont ressenti";
            Subtitle = IsSession ? "Leurs réactions t'attendaient en chemin." : "Leurs réactions t'attendaient à ce chapitre.";
        }
    });

    /// <summary>On quitte l'écran : le vocal en cours d'écoute s'arrête.</summary>
    public void Leave() => voices.Stop();

    [RelayCommand]
    private Task ReactAsync() =>
        navigator.GoToAsync(Routes.React, new Dictionary<string, object>
        {
            [Routes.BookIdParameter] = _bookId,
            [Routes.ChapterParameter] = _toChapter,
        });

    [RelayCommand]
    private Task ContinueAsync() => navigator.GoBackAsync();
}
