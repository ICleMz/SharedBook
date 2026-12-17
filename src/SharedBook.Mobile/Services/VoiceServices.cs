using Microsoft.Extensions.Logging;
using Plugin.Maui.Audio;
using SharedBook.Mobile.Core.Session;
using SharedBook.Mobile.Core.Voices;
using AudioEncoding = Plugin.Maui.Audio.Encoding;

namespace SharedBook.Mobile.Services;

/// <summary>Le micro, par Plugin.Maui.Audio : de l'AAC mono à 64 kbit/s, dans un fichier MP4 (.m4a).</summary>
internal sealed class MauiVoiceRecorder(IAudioManager audioManager) : IVoiceRecorder
{
    private IAudioRecorder? _recorder;

    public async Task<bool> RequestPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.Microphone>();
        if (status != PermissionStatus.Granted)
        {
            status = await Permissions.RequestAsync<Permissions.Microphone>();
        }

        return status == PermissionStatus.Granted;
    }

    public async Task StartAsync(string filePath)
    {
        _recorder = audioManager.CreateRecorder(RecordingOptions());
        try
        {
            await _recorder.StartAsync(filePath);
        }
        catch (Exception exception) when (exception is FailedToStartRecordingException or InvalidOperationException or NotSupportedException)
        {
            _recorder = null;
            throw new VoiceRecordingException("Le micro n'a pas pu démarrer. Réessaie dans un instant.", exception);
        }
    }

    public async Task StopAsync()
    {
        if (_recorder is { IsRecording: true } recorder)
        {
            await recorder.StopAsync();
        }

        _recorder = null;
    }

    private static AudioRecorderOptions RecordingOptions() => new()
    {
        Encoding = AudioEncoding.Aac,
        Channels = ChannelType.Mono,
        SampleRate = 44_100,
        BitRate = 64_000,

        // Mieux vaut une erreur claire qu'un fichier WAV que l'API refuserait.
        ThrowIfNotSupported = true,
#if IOS || MACCATALYST
        // Enregistrer puis réécouter : le son doit sortir par le haut-parleur, pas par l'écouteur du téléphone.
        Category = AVFoundation.AVAudioSessionCategory.PlayAndRecord,
        CategoryOptions = AVFoundation.AVAudioSessionCategoryOptions.DefaultToSpeaker,
#endif
    };
}

/// <summary>Le haut-parleur, par Plugin.Maui.Audio.</summary>
internal sealed class MauiAudioOutput(IAudioManager audioManager) : IAudioOutput
{
    public async Task<IAudioPlayback> OpenAsync(string filePath)
    {
        try
        {
            return new MauiAudioPlayback(await audioManager.CreatePlayerFromFileAsync(filePath, PlaybackOptions()));
        }
        catch (FailedToLoadAudioException exception)
        {
            throw new VoiceRecordingException("Ce vocal ne peut pas être lu.", exception);
        }
    }

    private static AudioPlayerOptions PlaybackOptions() => new()
    {
#if IOS || MACCATALYST
        // Un vocal s'entend même quand le téléphone est en mode silencieux, comme dans une messagerie.
        Category = AVFoundation.AVAudioSessionCategory.Playback,
#endif
    };
}

internal sealed class MauiAudioPlayback : IAudioPlayback
{
    private readonly IAudioPlayer _player;

    public MauiAudioPlayback(IAudioPlayer player)
    {
        _player = player;
        _player.PlaybackEnded += OnPlaybackEnded;
    }

    public event EventHandler? Ended;

    public TimeSpan Position => TimeSpan.FromSeconds(_player.CurrentPosition);

    public TimeSpan Duration => TimeSpan.FromSeconds(_player.Duration);

    public bool IsPlaying => _player.IsPlaying;

    public void Play() => _player.Play();

    public void Pause() => _player.Pause();

    public void Dispose()
    {
        _player.PlaybackEnded -= OnPlaybackEnded;
        _player.Stop();
        _player.Dispose();
    }

    // Le lecteur natif prévient depuis son propre fil : l'écran, lui, se met à jour sur le fil de l'interface.
    private void OnPlaybackEnded(object? sender, EventArgs e) =>
        MainThread.BeginInvokeOnMainThread(() => Ended?.Invoke(this, EventArgs.Empty));
}

/// <summary>Les dossiers de l'app, donnés par MAUI.</summary>
internal sealed class MauiAppFolders : IAppFolders
{
    public string Data => FileSystem.AppDataDirectory;

    public string Cache => FileSystem.CacheDirectory;
}

/// <summary>
/// Envoie la file d'attente des vocaux dès que c'est possible : quand l'app s'ouvre, quand on y revient,
/// et quand le réseau revient pendant qu'elle est ouverte.
/// </summary>
public sealed class VoiceOutboxSender(IVoiceOutbox outbox, SessionManager session, ILogger<VoiceOutboxSender> logger)
{
    public void Start(Window window)
    {
        window.Activated += (_, _) => SendPending();
        Connectivity.Current.ConnectivityChanged += (_, args) =>
        {
            if (args.NetworkAccess == NetworkAccess.Internet)
            {
                SendPending();
            }
        };
    }

    // Lancé par des événements : aucune erreur ne doit remonter jusqu'à eux, elle fermerait l'app.
    private async void SendPending()
    {
        try
        {
            if (await session.HasSessionAsync())
            {
                await outbox.SendPendingAsync();
            }
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "La file d'attente des vocaux n'a pas pu être envoyée.");
        }
    }
}
