using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.Api;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.Voices;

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

/// <summary>Les trois façons de réagir.</summary>
public enum ReactionKind
{
    Emotion,
    Text,
    Voice,
}

/// <summary>
/// Réagir à un chapitre : une émotion, quelques mots, ou un vocal.
/// Les règles restent celles de l'API : on ne réagit qu'au chapitre en cours ou au dernier terminé.
/// </summary>
/// <remarks>
/// Le vocal : un appui démarre l'enregistrement, un appui l'arrête (tenir le doigt trois minutes, un livre dans
/// l'autre main, serait pénible). On peut alors le réécouter, ou recommencer. Publié, il passe par la file d'attente
/// du téléphone : sans réseau, il partira plus tard, mais il n'est jamais perdu.
/// </remarks>
public sealed partial class ReactViewModel(
    IApiClient api,
    INavigator navigator,
    IDialogService dialogs,
    IVoiceRecorder recorder,
    VoicePlayer player,
    IVoiceOutbox outbox,
    IAppFolders folders,
    TimeProvider timeProvider) : ViewModelBase, IReceivesParameters
{
    /// <summary>
    /// L'enregistrement s'arrête tout seul une seconde avant les 3 minutes : l'encodage peut allonger un peu le fichier,
    /// et l'API refuserait un vocal de 3 minutes et quelques millisecondes.
    /// </summary>
    public static readonly TimeSpan MaxRecordingDuration = VoiceRecordings.MaxDuration - TimeSpan.FromSeconds(1);

    /// <summary>Le compteur de l'enregistrement se met à jour quatre fois par seconde.</summary>
    private static readonly TimeSpan RecordingTick = TimeSpan.FromMilliseconds(250);

    private Guid _bookId;
    private Guid _authorId;
    private int? _requestedChapter;
    private string? _recordingPath;
    private DateTimeOffset _recordingStartedAt;

    public ObservableCollection<ChapterOption> Chapters { get; } = [];

    public IReadOnlyList<EmotionOption> EmotionOptions { get; } = [.. Emotions.All.Select(emotion => new EmotionOption(emotion))];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmotionMode), nameof(IsTextMode), nameof(IsVoiceMode))]
    public partial ReactionKind Kind { get; set; } = ReactionKind.Emotion;

    public bool IsEmotionMode => Kind == ReactionKind.Emotion;

    public bool IsTextMode => Kind == ReactionKind.Text;

    public bool IsVoiceMode => Kind == ReactionKind.Voice;

    [ObservableProperty]
    public partial string Text { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VisibilityHelp))]
    public partial bool IsForFriends { get; set; } = true;

    public string VisibilityHelp => IsForFriends
        ? "Tes amis la découvriront en terminant ce chapitre, pas avant."
        : "Elle reste dans ton carnet de lecture : personne d'autre ne la verra.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsReadyToRecord), nameof(RecordHelp))]
    public partial bool IsRecording { get; set; }

    /// <summary>Le vocal qu'on vient d'enregistrer, à réécouter avant de le publier.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasRecording), nameof(IsReadyToRecord))]
    public partial VoiceNote? Recording { get; set; }

    public bool HasRecording => Recording is not null;

    /// <summary>Ni enregistrement en cours, ni vocal enregistré : on montre le gros bouton du micro.</summary>
    public bool IsReadyToRecord => !IsRecording && !HasRecording;

    /// <summary>« 0:42 » pendant l'enregistrement.</summary>
    [ObservableProperty]
    public partial string RecordingTime { get; set; } = VoiceNote.Format(TimeSpan.Zero);

    public string RecordHelp => IsRecording
        ? $"Appuie pour arrêter · {VoiceNote.Format(VoiceRecordings.MaxDuration)} au plus"
        : "Appuie pour enregistrer ton vocal";

    private TimeSpan RecordingElapsed => timeProvider.GetUtcNow() - _recordingStartedAt;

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

        // L'auteur des vocaux mis en attente : la file ne les envoie que sous son nom.
        _authorId = (await api.GetMeAsync(CancellationToken.None)).Id;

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

    /// <summary>
    /// On quitte l'écran : l'enregistrement et l'écoute s'arrêtent, et un vocal qui n'a pas été publié est effacé.
    /// </summary>
    public async Task LeaveAsync()
    {
        player.Stop();
        if (IsRecording)
        {
            IsRecording = false;
            await recorder.StopAsync();
        }

        DiscardRecording();
    }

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
    private Task ShowEmotionsAsync() => ShowAsync(ReactionKind.Emotion);

    [RelayCommand]
    private Task ShowTextAsync() => ShowAsync(ReactionKind.Text);

    [RelayCommand]
    private Task ShowVoiceAsync() => ShowAsync(ReactionKind.Voice);

    [RelayCommand]
    private void ShareWithFriends() => IsForFriends = true;

    [RelayCommand]
    private void KeepPrivate() => IsForFriends = false;

    /// <summary>Un appui démarre l'enregistrement, le suivant l'arrête.</summary>
    [RelayCommand]
    private async Task ToggleRecordingAsync()
    {
        if (IsRecording)
        {
            await StopRecordingAsync();
            return;
        }

        ErrorMessage = null;
        if (!await recorder.RequestPermissionAsync())
        {
            ErrorMessage = "SharedBook a besoin du micro pour enregistrer ton vocal. Autorise-le dans les réglages du téléphone.";
            return;
        }

        player.Stop();
        DiscardRecording();
        Directory.CreateDirectory(folders.Cache);
        _recordingPath = Path.Combine(folders.Cache, $"recording-{Guid.NewGuid():N}{VoiceRecordings.FileExtension}");

        try
        {
            await recorder.StartAsync(_recordingPath);
        }
        catch (VoiceRecordingException exception)
        {
            ErrorMessage = exception.Message;
            _recordingPath = null;
            return;
        }

        _recordingStartedAt = timeProvider.GetUtcNow();
        RecordingTime = VoiceNote.Format(TimeSpan.Zero);
        IsRecording = true;
        _ = FollowRecordingAsync();
    }

    /// <summary>On efface le vocal enregistré pour en refaire un.</summary>
    [RelayCommand]
    private void RestartRecording()
    {
        player.Stop();
        DiscardRecording();
    }

    [RelayCommand]
    private Task PublishAsync() => RunAsync(async () =>
    {
        var chapter = Chapters.FirstOrDefault(option => option.IsSelected);
        if (chapter is null)
        {
            ErrorMessage = "Choisis un chapitre.";
            return;
        }

        var visibility = IsForFriends ? ReactionVisibility.Friends : ReactionVisibility.Private;
        if (IsVoiceMode)
        {
            await PublishVoiceAsync(chapter.Number, visibility);
            return;
        }

        var content = BuildContent();
        if (content is null)
        {
            ErrorMessage = IsEmotionMode ? "Choisis une émotion." : "Écris quelques mots.";
            return;
        }

        await api.PostReactionAsync(_bookId, chapter.Number, new PostReactionRequest(content, visibility), CancellationToken.None);
        await navigator.GoBackAsync();
    });

    private async Task ShowAsync(ReactionKind kind)
    {
        if (kind != ReactionKind.Voice && IsRecording)
        {
            await StopRecordingAsync();
        }

        if (kind != ReactionKind.Voice)
        {
            player.Stop();
        }

        Kind = kind;
    }

    /// <summary>
    /// Le vocal entre d'abord dans la file d'attente du téléphone : à partir de là, il ne peut plus être perdu.
    /// Puis on essaie de l'envoyer tout de suite.
    /// </summary>
    private async Task PublishVoiceAsync(int chapter, ReactionVisibility visibility)
    {
        if (IsRecording)
        {
            await StopRecordingAsync();
        }

        if (Recording?.LocalPath is not { } recordingPath)
        {
            ErrorMessage = "Enregistre d'abord ton vocal.";
            return;
        }

        player.Stop();
        var voice = new PendingVoice(
            Guid.CreateVersion7(),
            _authorId,
            _bookId,
            chapter,
            visibility,
            timeProvider.GetUtcNow());
        await outbox.EnqueueAsync(voice, recordingPath);
        _recordingPath = null;
        Recording = null;

        var stillWaiting = (await outbox.SendPendingAsync(_bookId, CancellationToken.None))
            .FirstOrDefault(waiting => waiting.Id == voice.Id);
        if (stillWaiting is { IsRejected: true })
        {
            await dialogs.AlertAsync("Vocal refusé", stillWaiting.RejectedReason!, "OK");
        }
        else if (stillWaiting is not null)
        {
            await dialogs.AlertAsync(
                "Vocal en attente",
                "Pas de réseau pour l'instant : ton vocal est gardé sur le téléphone, et partira tout seul dès que possible.",
                "OK");
        }

        await navigator.GoBackAsync();
    }

    /// <summary>Le compteur de l'enregistrement, qui l'arrête tout seul à la limite.</summary>
    private async Task FollowRecordingAsync()
    {
        while (IsRecording)
        {
            var elapsed = RecordingElapsed;
            RecordingTime = VoiceNote.Format(elapsed);
            if (elapsed >= MaxRecordingDuration)
            {
                await StopRecordingAsync();
                return;
            }

            await Task.Delay(RecordingTick, timeProvider);
        }
    }

    private async Task StopRecordingAsync()
    {
        if (!IsRecording || _recordingPath is null)
        {
            return;
        }

        var duration = RecordingElapsed < MaxRecordingDuration ? RecordingElapsed : MaxRecordingDuration;
        IsRecording = false;
        await recorder.StopAsync();
        Recording = player.Local(_recordingPath, duration);
    }

    private void DiscardRecording()
    {
        if (_recordingPath is not null && File.Exists(_recordingPath))
        {
            File.Delete(_recordingPath);
        }

        _recordingPath = null;
        Recording = null;
        RecordingTime = VoiceNote.Format(TimeSpan.Zero);
    }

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
