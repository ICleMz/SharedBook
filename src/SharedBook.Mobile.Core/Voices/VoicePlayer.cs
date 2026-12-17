using SharedBook.Mobile.Core.Api;

namespace SharedBook.Mobile.Core.Voices;

/// <summary>
/// Joue les vocaux, un seul à la fois : en lancer un arrête le précédent.
/// Le vocal d'un ami est téléchargé à sa première écoute, puis gardé en cache ; l'écouter éteint sa pastille « nouveau ».
/// </summary>
/// <remarks>Il n'y en a qu'un pour toute l'app. Ses méthodes s'appellent depuis le fil de l'interface.</remarks>
public sealed class VoicePlayer(IAudioOutput output, IApiClient api, IAppFolders folders, TimeProvider timeProvider)
{
    /// <summary>La barre de progression avance cinq fois par seconde.</summary>
    private static readonly TimeSpan ProgressInterval = TimeSpan.FromMilliseconds(200);

    private VoiceNote? _current;
    private IAudioPlayback? _playback;
    private CancellationTokenSource? _following;

    // Chaque nouvelle demande d'écoute prend un numéro : un téléchargement qui finit après qu'on a lancé
    // un autre vocal ne doit pas le couvrir.
    private int _request;

    /// <summary>Le vocal publié d'un ami (ou le sien), décrit par l'API.</summary>
    public VoiceNote Remote(Guid reactionId, TimeSpan duration, bool isUnheard) =>
        new(this, duration, reactionId, localPath: null, isUnheard);

    /// <summary>Un enregistrement qui est déjà sur le téléphone, pour le réécouter avant de le publier.</summary>
    public VoiceNote Local(string filePath, TimeSpan duration) =>
        new(this, duration, reactionId: null, filePath, isUnheard: false);

    /// <summary>Lance l'écoute de ce vocal, la met en pause, ou la reprend.</summary>
    public async Task ToggleAsync(VoiceNote note)
    {
        ArgumentNullException.ThrowIfNull(note);

        if (note == _current && _playback is { } playback)
        {
            if (playback.IsPlaying)
            {
                playback.Pause();
                note.IsPlaying = false;
            }
            else
            {
                StartPlaying(note, playback);
            }

            return;
        }

        Stop();
        var request = ++_request;
        _current = note;
        note.Problem = null;
        note.IsLoading = true;
        try
        {
            var filePath = note.LocalPath ?? await DownloadAsync(note.ReactionId!.Value);
            var opened = await output.OpenAsync(filePath);
            if (request != _request)
            {
                opened.Dispose();
                return;
            }

            _playback = opened;
            opened.Ended += (_, _) => OnEnded(note, opened);
            StartPlaying(note, opened);
        }
        // TaskCanceledException : le délai d'attente du client HTTP est dépassé.
        catch (Exception exception) when (exception is ApiException or HttpRequestException or TaskCanceledException
                                              or IOException or VoiceRecordingException)
        {
            if (request == _request)
            {
                _current = null;
                note.Problem = exception is VoiceRecordingException
                    ? "Ce vocal ne peut pas être lu."
                    : "Impossible de charger ce vocal. Vérifie ta connexion.";
            }

            return;
        }
        finally
        {
            note.IsLoading = false;
        }

        await MarkListenedAsync(note);
    }

    /// <summary>Arrête le vocal en cours, s'il y en a un : en quittant un écran, par exemple.</summary>
    public void Stop()
    {
        _request++;
        _following?.Cancel();
        _following = null;
        _playback?.Dispose();
        _playback = null;

        if (_current is { } note)
        {
            note.IsPlaying = false;
            note.Progress = 0;
            _current = null;
        }
    }

    private void StartPlaying(VoiceNote note, IAudioPlayback playback)
    {
        playback.Play();
        note.IsPlaying = true;

        _following?.Cancel();
        _following = new CancellationTokenSource();
        _ = FollowProgressAsync(note, playback, _following.Token);
    }

    private async Task FollowProgressAsync(VoiceNote note, IAudioPlayback playback, CancellationToken cancellationToken)
    {
        try
        {
            while (playback.IsPlaying && !cancellationToken.IsCancellationRequested)
            {
                var duration = playback.Duration > TimeSpan.Zero ? playback.Duration : note.Duration;
                note.Progress = duration > TimeSpan.Zero ? Math.Clamp(playback.Position / duration, 0, 1) : 0;
                await Task.Delay(ProgressInterval, timeProvider, cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Un autre vocal a pris la place, ou l'écran se ferme.
        }
    }

    private void OnEnded(VoiceNote note, IAudioPlayback playback)
    {
        if (_playback == playback)
        {
            Stop();
        }

        note.IsPlaying = false;
        note.Progress = 0;
    }

    /// <summary>Le fichier du vocal, depuis le cache s'il a déjà été écouté, sinon téléchargé.</summary>
    private async Task<string> DownloadAsync(Guid reactionId)
    {
        var directory = Path.Combine(folders.Cache, "voices");
        var filePath = Path.Combine(directory, reactionId + ".m4a");
        if (File.Exists(filePath))
        {
            return filePath;
        }

        // Téléchargé à côté, puis renommé : une coupure en plein téléchargement ne laisse pas un fichier tronqué en cache.
        Directory.CreateDirectory(directory);
        var partialPath = filePath + ".part";
        await using (var file = File.Create(partialPath))
        {
            await api.DownloadVoiceAsync(reactionId, file, CancellationToken.None);
        }

        File.Move(partialPath, filePath, overwrite: true);
        return filePath;
    }

    /// <summary>
    /// La pastille s'éteint tout de suite à l'écran. Si l'API ne peut pas être prévenue (pas de réseau),
    /// elle réapparaîtra au prochain chargement : ce n'est pas grave.
    /// </summary>
    private async Task MarkListenedAsync(VoiceNote note)
    {
        if (!note.IsUnheard || note.ReactionId is not { } reactionId)
        {
            return;
        }

        note.IsUnheard = false;
        try
        {
            await api.MarkVoiceListenedAsync(reactionId, CancellationToken.None);
        }
        catch (Exception exception) when (exception is ApiException or HttpRequestException)
        {
            // Voir plus haut.
        }
    }
}
