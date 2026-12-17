using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Voices;

namespace SharedBook.Mobile.Core.ViewModels;

/// <summary>
/// L'écran d'un livre : où j'en suis, « J'ai fini le chapitre » (un ou plusieurs d'un coup), ce qui m'attend plus loin
/// selon mon mode de lecture, et les réactions du dernier chapitre terminé.
/// </summary>
public sealed partial class BookViewModel(
    IApiClient api,
    INavigator navigator,
    IDialogService dialogs,
    VoicePlayer voices,
    IVoiceOutbox outbox,
    TimeProvider timeProvider) : ViewModelBase, IReceivesParameters
{
    private Guid _bookId;

    public ObservableCollection<ReactionCard> LastChapterReactions { get; } = [];

    /// <summary>En mode Tout voir : les réactions des chapitres pas encore lus, avec leur contenu.</summary>
    public ObservableCollection<ReactionCard> UpcomingReactions { get; } = [];

    /// <summary>En mode Repères : les chapitres où des amis ont réagi, après le prochain arrêt.</summary>
    public ObservableCollection<LandmarkItem> LaterLandmarks { get; } = [];

    public IReadOnlyList<ReadingModeOption> ModeOptions { get; } = ReadingModes.CreateOptions(ReadingMode.Landmarks);

    /// <summary>Les cinq étoiles pour noter le livre, une fois terminé.</summary>
    public IReadOnlyList<StarOption> StarOptions { get; } = Ratings.CreateOptions();

    /// <summary>Les notes de mes amis : ce sont les seules qu'on voit une à une.</summary>
    public ObservableCollection<FriendRatingItem> FriendRatings { get; } = [];

    /// <summary>La moyenne publique, en mots : « 4,3 ★ · 37 notes ».</summary>
    [ObservableProperty]
    public partial string? AverageText { get; set; }

    [ObservableProperty]
    public partial string RatingPrompt { get; set; } = "Ta note ?";

    [ObservableProperty]
    public partial string Title { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Authors { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? Summary { get; set; }

    [ObservableProperty]
    public partial string CoverColor { get; set; } = "#2D4A7A";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FinishChapterText), nameof(CanDecreaseTarget))]
    [NotifyCanExecuteChangedFor(nameof(DecreaseTargetCommand))]
    public partial int CurrentChapter { get; set; }

    /// <summary>Le chapitre que le lecteur dit avoir terminé : le chapitre en cours, ou plus loin après une longue session.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(FinishChapterText), nameof(CanDecreaseTarget))]
    [NotifyCanExecuteChangedFor(nameof(DecreaseTargetCommand))]
    public partial int TargetChapter { get; set; }

    [ObservableProperty]
    public partial bool IsFinished { get; set; }

    [ObservableProperty]
    public partial string StatusText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? LastChapterTitle { get; set; }

    [ObservableProperty]
    public partial ReadingMode Mode { get; set; } = ReadingMode.Landmarks;

    [ObservableProperty]
    public partial string ModeDescription { get; set; } = ReadingModes.DescriptionFor(ReadingMode.Landmarks);

    /// <summary>« Fin du chapitre 5 : Manon y a laissé un vocal. » En mode Repères seulement.</summary>
    [ObservableProperty]
    public partial string? NextStop { get; set; }

    /// <summary>Ce qu'on dit quand rien n'attend le lecteur plus loin (ou qu'il a choisi la surprise).</summary>
    [ObservableProperty]
    public partial string? AheadMessage { get; set; }

    /// <summary>« 1 vocal attend le réseau pour partir. », ou pourquoi l'un d'eux a été refusé.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPendingVoices))]
    public partial string? PendingVoicesText { get; set; }

    public bool HasPendingVoices => PendingVoicesText is not null;

    public string FinishChapterText => TargetChapter > CurrentChapter
        ? $"J'ai fini les chapitres {CurrentChapter} à {TargetChapter}"
        : $"J'ai fini le chapitre {CurrentChapter}";

    public bool CanDecreaseTarget => TargetChapter > CurrentChapter;

    public void Receive(IDictionary<string, object> parameters)
    {
        if (parameters.TryGetValue(Routes.BookIdParameter, out var value) && value is Guid bookId)
        {
            _bookId = bookId;
        }
    }

    public Task LoadAsync() => RunAsync(async () =>
    {
        // Les vocaux en attente sont sur le téléphone : on les annonce avant tout appel à l'API, même sans réseau.
        ShowPendingVoices(await outbox.ListAsync(_bookId));

        var book = await api.GetBookAsync(_bookId, CancellationToken.None);
        var reading = await api.GetReadingAsync(_bookId, CancellationToken.None);

        Title = book.Title;
        Authors = string.Join(", ", book.Authors);
        Summary = book.Summary;
        CoverColor = Covers.ColorFor(book.Title);
        CurrentChapter = reading.CurrentChapter;
        TargetChapter = reading.CurrentChapter;
        IsFinished = reading.FinishedAt is not null;
        StatusText = IsFinished ? "Tu as terminé ce livre" : $"Tu lis le chapitre {reading.CurrentChapter}";
        ApplyMode(reading.Mode);
        ShowMyRating(reading.Rating);

        await LoadLastChapterAsync(reading.LastFinishedChapter);
        await LoadUpcomingAsync();
        await LoadRatingsAsync();

        // Des vocaux de ce livre attendaient peut-être le réseau : on retente au passage.
        ShowPendingVoices(await outbox.SendPendingAsync(_bookId, CancellationToken.None));
    });

    /// <summary>On quitte l'écran : le vocal en cours d'écoute s'arrête.</summary>
    public void Leave() => voices.Stop();

    /// <summary>Noter le livre (ou changer sa note) : possible une fois le livre terminé.</summary>
    [RelayCommand]
    private Task RateAsync(StarOption option) => RunAsync(async () =>
    {
        await api.RateBookAsync(_bookId, option.Value, CancellationToken.None);
        ShowMyRating(option.Value);
        await LoadRatingsAsync();
    });

    /// <summary>Une longue session : le lecteur indique jusqu'où il a lu.</summary>
    [RelayCommand]
    private void IncreaseTarget() => TargetChapter++;

    [RelayCommand(CanExecute = nameof(CanDecreaseTarget))]
    private void DecreaseTarget() => TargetChapter--;

    /// <summary>
    /// Le moment magique : on enregistre la progression, puis on découvre tout ce que la session a débloqué,
    /// du chapitre qu'on lisait jusqu'au dernier chapitre terminé.
    /// </summary>
    [RelayCommand]
    private Task FinishChapterAsync() => RunAsync(async () =>
    {
        // Les vocaux en attente de ce livre partent d'abord : placés au chapitre que le lecteur s'apprête à quitter,
        // ils seraient refusés une fois sa progression enregistrée.
        var pending = await outbox.SendPendingAsync(_bookId, CancellationToken.None);
        ShowPendingVoices(pending);
        if (pending.Any(voice => !voice.IsRejected))
        {
            ErrorMessage = "Ton vocal n'est pas encore parti, et il doit partir avant que tu avances. Vérifie ta connexion.";
            return;
        }

        voices.Stop();
        var fromChapter = CurrentChapter;
        var finishedChapter = Math.Max(TargetChapter, CurrentChapter);
        await api.FinishChapterAsync(_bookId, finishedChapter, CancellationToken.None);
        await navigator.GoToAsync(Routes.Revelation, new Dictionary<string, object>
        {
            [Routes.BookIdParameter] = _bookId,
            [Routes.FromChapterParameter] = fromChapter,
            [Routes.ChapterParameter] = finishedChapter,
        });
    });

    /// <summary>
    /// Change ce que le lecteur voit à l'avance. Passer en « Tout voir » se confirme : ce qu'on a lu, on ne peut pas l'oublier.
    /// </summary>
    [RelayCommand]
    private async Task SelectModeAsync(ReadingModeOption option)
    {
        if (option.Mode == Mode || IsBusy)
        {
            return;
        }

        if (option.Mode == ReadingMode.Everything && !await dialogs.ConfirmAsync(
                "Tout voir ?",
                "Tu verras ce que tes amis ont dit des chapitres que tu n'as pas encore lus. Une fois lu, impossible de l'oublier.",
                "Tout voir",
                "Annuler"))
        {
            return;
        }

        await RunAsync(async () =>
        {
            await api.ChangeReadingModeAsync(_bookId, option.Mode, CancellationToken.None);
            ApplyMode(option.Mode);
            await LoadUpcomingAsync();
        });
    }

    [RelayCommand]
    private Task ReactAsync() =>
        navigator.GoToAsync(Routes.React, new Dictionary<string, object> { [Routes.BookIdParameter] = _bookId });

    [RelayCommand]
    private async Task FinishBookAsync()
    {
        await RunAsync(() => api.FinishBookAsync(_bookId, CancellationToken.None));
        await LoadAsync();
    }

    private void ShowPendingVoices(IReadOnlyList<PendingVoice> pending)
    {
        var waiting = pending.Count(voice => !voice.IsRejected);
        var rejected = pending.FirstOrDefault(voice => voice.IsRejected);

        PendingVoicesText = (waiting, rejected) switch
        {
            (1, _) => "1 vocal attend le réseau pour partir.",
            ( > 1, _) => $"{waiting} vocaux attendent le réseau pour partir.",
            (_, { } refused) => $"Un vocal n'a pas pu être publié : {refused.RejectedReason}",
            _ => null,
        };
    }

    private void ShowMyRating(int? stars)
    {
        Ratings.Fill(StarOptions, stars);
        RatingPrompt = stars is null ? "Ta note ?" : "Ta note";
    }

    private async Task LoadRatingsAsync()
    {
        var ratings = await api.GetBookRatingsAsync(_bookId, CancellationToken.None);

        AverageText = Ratings.DescribeAverage(ratings.Count, ratings.Average) ?? "Pas encore de note.";
        FriendRatings.Clear();
        foreach (var friend in ratings.Friends)
        {
            FriendRatings.Add(new FriendRatingItem(friend.Name, Ratings.Stars(friend.Stars)));
        }
    }

    private void ApplyMode(ReadingMode mode)
    {
        Mode = mode;
        ModeDescription = ReadingModes.DescriptionFor(mode);
        ReadingModes.Select(ModeOptions, mode);
    }

    private async Task LoadLastChapterAsync(int lastFinishedChapter)
    {
        LastChapterReactions.Clear();
        LastChapterTitle = null;
        if (lastFinishedChapter < 1)
        {
            return;
        }

        var reactions = await api.GetChapterReactionsAsync(_bookId, lastFinishedChapter, CancellationToken.None);
        var now = timeProvider.GetUtcNow();
        foreach (var reaction in reactions)
        {
            LastChapterReactions.Add(ReactionCard.From(reaction, now, voices));
        }

        LastChapterTitle = reactions.Count switch
        {
            0 => $"Chapitre {lastFinishedChapter} · pas encore de réaction",
            1 => $"Chapitre {lastFinishedChapter} · 1 réaction",
            _ => $"Chapitre {lastFinishedChapter} · {reactions.Count} réactions",
        };
    }

    /// <summary>Ce qui attend le lecteur plus loin : l'API n'envoie que ce que son mode lui permet de voir.</summary>
    private async Task LoadUpcomingAsync()
    {
        NextStop = null;
        AheadMessage = null;
        LaterLandmarks.Clear();
        UpcomingReactions.Clear();

        if (IsFinished)
        {
            return;
        }

        if (Mode == ReadingMode.Surprise)
        {
            AheadMessage = "Mode surprise : rien ne t'est montré à l'avance.";
            return;
        }

        var upcoming = await api.GetUpcomingReactionsAsync(_bookId, CancellationToken.None);
        if (upcoming.Count == 0)
        {
            AheadMessage = "Aucune réaction de tes amis plus loin dans le livre, pour l'instant.";
            return;
        }

        if (Mode == ReadingMode.Landmarks)
        {
            NextStop = ReadingModes.DescribeNextStop(upcoming);
            foreach (var landmark in ReadingModes.DescribeLaterLandmarks(upcoming))
            {
                LaterLandmarks.Add(landmark);
            }

            return;
        }

        var now = timeProvider.GetUtcNow();
        foreach (var reaction in upcoming.Where(reaction => reaction.Content is not null))
        {
            UpcomingReactions.Add(ReactionCard.From(reaction, now, voices));
        }
    }
}
