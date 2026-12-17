namespace SharedBook.Mobile.Core.Voices;

/// <summary>
/// Le micro du téléphone. L'implémentation (Plugin.Maui.Audio) est dans l'app MAUI :
/// les view models se testent avec un faux micro.
/// </summary>
public interface IVoiceRecorder
{
    /// <summary>Demande l'accès au micro, la première fois. Faux si le lecteur refuse.</summary>
    Task<bool> RequestPermissionAsync();

    /// <summary>Commence à enregistrer, en AAC, dans ce fichier.</summary>
    /// <exception cref="VoiceRecordingException">Le micro n'a pas pu démarrer.</exception>
    Task StartAsync(string filePath);

    /// <summary>Arrête l'enregistrement : le fichier est complet.</summary>
    Task StopAsync();
}

/// <summary>Le haut-parleur : ouvre un fichier audio pour l'écouter.</summary>
public interface IAudioOutput
{
    /// <exception cref="VoiceRecordingException">Le fichier n'a pas pu être ouvert.</exception>
    Task<IAudioPlayback> OpenAsync(string filePath);
}

/// <summary>L'écoute d'un fichier audio, de sa première lecture jusqu'à ce qu'on la ferme.</summary>
public interface IAudioPlayback : IDisposable
{
    TimeSpan Position { get; }

    TimeSpan Duration { get; }

    bool IsPlaying { get; }

    /// <summary>La lecture est arrivée au bout. Toujours levé sur le fil de l'interface.</summary>
    event EventHandler? Ended;

    /// <summary>Lance la lecture, ou la reprend là où elle s'était arrêtée.</summary>
    void Play();

    void Pause();
}

/// <summary>Les dossiers de l'app sur le téléphone.</summary>
public interface IAppFolders
{
    /// <summary>Gardé tant que l'app est installée : la file d'attente des vocaux.</summary>
    string Data { get; }

    /// <summary>Que le système peut vider quand il manque de place : les vocaux écoutés, l'enregistrement en cours.</summary>
    string Cache { get; }
}

/// <summary>Le micro ou le haut-parleur n'a pas pu faire ce qu'on lui demandait.</summary>
public sealed class VoiceRecordingException(string message, Exception? innerException = null) : Exception(message, innerException);
