using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>Un chapitre auquel on peut réagir : celui en cours, ou celui qu'on vient de finir.</summary>
public sealed partial class ChapterOption(int number, string state) : ObservableObject
{
    public int Number { get; } = number;

    public string Label { get; } = $"Chapitre {number}";

    public string State { get; } = state;

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

public sealed partial class EmotionOption(Emotion emotion) : ObservableObject
{
    public Emotion Emotion { get; } = emotion;

    public string Label { get; } = Emotions.LabelFor(emotion);

    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}

/// <summary>
/// Réagir à un chapitre : une émotion ou quelques mots (les vocaux viendront avec le stockage des fichiers).
/// Les règles restent celles de l'API : on ne réagit qu'au chapitre en cours ou au dernier terminé.
/// </summary>
public sealed partial class ReactViewModel(IApiClient api, INavigator navigator) : ViewModelBase, IReceivesParameters
{
    private Guid _bookId;
    private int? _requestedChapter;

    public ObservableCollection<ChapterOption> Chapters { get; } = [];

    public IReadOnlyList<EmotionOption> EmotionOptions { get; } = [.. Emotions.All.Select(emotion => new EmotionOption(emotion))];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsTextMode))]
    public partial bool IsEmotionMode { get; set; } = true;

    public bool IsTextMode => !IsEmotionMode;

    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibilityHelp))]
    public partial bool IsForFriends { get; set; } = true;

    public string VisibilityHelp => IsForFriends
        ? "Tes amis la découvriront en terminant ce chapitre, pas avant."
        : "Elle reste dans ton carnet de lecture : personne d'autre ne la verra.";

    public void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.BookIdParameter, out var bookId) && bookId is Guid id)
        {
            _bookId = id;
        }

        _requestedChapter = parameters.TryGetValue(Routes.ChapterParameter, out var chapter) && chapter is int number ? number : null;
    }

    public Task LoadAsync() => RunAsync(async () =>
    {
        var reading = await api.GetReadingAsync(_bookId, CancellationToken.None);

        Chapters.Clear();
        if (reading.LastFinishedChapter >= 1)
        {
            Chapters.Add(new ChapterOption(reading.LastFinishedChapter, "que tu viens de finir"));
        }

        if (reading.FinishedAt is null)
        {
            Chapters.Add(new ChapterOption(reading.CurrentChapter, "que tu lis"));
        }

        var selected = Chapters.FirstOrDefault(option => option.Number == _requestedChapter) ?? Chapters.LastOrDefault();
        if (selected is not null)
        {
            selected.IsSelected = true;
        }
    });

    [RelayCommand]
    private void SelectChapter(ChapterOption option)
    {
        foreach (var chapter in Chapters)
        {
            chapter.IsSelected = chapter == option;
        }
    }

    [RelayCommand]
    private void SelectEmotion(EmotionOption option)
    {
        foreach (var emotion in EmotionOptions)
        {
            emotion.IsSelected = emotion == option;
        }
    }

    [RelayCommand]
    private void ShowEmotions() => IsEmotionMode = true;

    [RelayCommand]
    private void ShowText() => IsEmotionMode = false;

    [RelayCommand]
    private void ShareWithFriends() => IsForFriends = true;

    [RelayCommand]
    private void KeepPrivate() => IsForFriends = false;

    [RelayCommand]
    private Task PublishAsync() => RunAsync(async () =>
    {
        var chapter = Chapters.FirstOrDefault(option => option.IsSelected);
        var content = BuildContent();
        if (chapter is null || content is null)
        {
            ErrorMessage = IsEmotionMode ? "Choisis une émotion." : "Écris quelques mots.";
            return;
        }

        var visibility = IsForFriends ? ReactionVisibility.Friends : ReactionVisibility.Private;
        await api.PostReactionAsync(_bookId, chapter.Number, new PostReactionRequest(content, visibility), CancellationToken.None);
        await navigator.GoBackAsync();
    });

    private ReactionContent? BuildContent()
    {
        if (IsEmotionMode)
        {
            var emotion = EmotionOptions.FirstOrDefault(option => option.IsSelected);
            return emotion is null ? null : new EmotionReactionContent(emotion.Emotion);
        }

        return string.IsNullOrWhiteSpace(Text) ? null : new TextReactionContent(Text.Trim());
    }
}
