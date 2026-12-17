using System.Net;
using System.Text.Json;
using SharedBook.Contracts.Reactions;
using SharedBook.Mobile.Core.Api;

namespace SharedBook.Mobile.Core.Voices;

/// <summary>
/// Un vocal enregistré qui attend d'être publié. Son identifiant est choisi dès l'enregistrement :
/// renvoyé après une coupure réseau, il est reconnu par l'API au lieu d'être publié deux fois.
/// </summary>
/// <param name="AuthorId">Son auteur : il ne part que si c'est lui qui est connecté.</param>
/// <param name="RejectedReason">Pourquoi l'API l'a refusé, s'il l'a été : il n'est alors plus renvoyé.</param>
public sealed record PendingVoice(
    Guid Id,
    Guid AuthorId,
    Guid BookId,
    int Chapter,
    ReactionVisibility Visibility,
    DateTimeOffset RecordedAt,
    string? RejectedReason = null)
{
    public bool IsRejected => RejectedReason is not null;
}

/// <summary>
/// La file d'attente des vocaux : une fois publié par le lecteur, un vocal ne doit jamais être perdu,
/// même sans réseau. Il attend ici jusqu'à ce que l'API l'ait bien reçu.
/// </summary>
public interface IVoiceOutbox
{
    /// <summary>Range un vocal dans la file. Le fichier de l'enregistrement y est déplacé.</summary>
    Task EnqueueAsync(PendingVoice voice, string recordingPath);

    /// <summary>Les vocaux en attente (ceux de ce livre, si on le précise), du plus ancien au plus récent, refusés compris.</summary>
    Task<IReadOnlyList<PendingVoice>> ListAsync(Guid? bookId = null);

    /// <summary>
    /// Envoie ce qui peut l'être, un vocal à la fois, dans l'ordre où ils ont été enregistrés.
    /// Sans réseau, s'arrête sans erreur. Renvoie ce qui reste en attente pour l'utilisateur connecté
    /// (pour tout le monde, si on n'a pas pu savoir qui c'est).
    /// </summary>
    Task<IReadOnlyList<PendingVoice>> SendPendingAsync(Guid? bookId = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// La file d'attente dans un dossier de l'app : pour chaque vocal, son fichier audio et une fiche JSON.
/// </summary>
/// <remarks>
/// La fiche est écrite dans un fichier temporaire, puis renommée : une app coupée en pleine écriture ne laisse
/// jamais de fiche à moitié écrite. C'est la fiche qui fait exister le vocal dans la file : on la supprime en premier
/// une fois le vocal publié, et un fichier audio sans fiche est ignoré.
/// </remarks>
public sealed class VoiceOutbox(IAppFolders folders, IApiClient api) : IVoiceOutbox, IDisposable
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // Un seul envoi à la fois : le retour du réseau et le retour dans l'app peuvent le déclencher ensemble.
    private readonly SemaphoreSlim _sending = new(1, 1);

    private string Directory => Path.Combine(folders.Data, "voice-outbox");

    public async Task EnqueueAsync(PendingVoice voice, string recordingPath)
    {
        ArgumentNullException.ThrowIfNull(voice);

        System.IO.Directory.CreateDirectory(Directory);
        File.Move(recordingPath, AudioPath(voice.Id), overwrite: true);
        await WriteAsync(voice);
    }

    public Task<IReadOnlyList<PendingVoice>> ListAsync(Guid? bookId = null)
    {
        if (!System.IO.Directory.Exists(Directory))
        {
            return Task.FromResult<IReadOnlyList<PendingVoice>>([]);
        }

        IReadOnlyList<PendingVoice> voices =
        [
            .. System.IO.Directory.EnumerateFiles(Directory, "*.json")
                .Select(Read)
                .OfType<PendingVoice>()
                .Where(voice => bookId is null || voice.BookId == bookId)
                .OrderBy(voice => voice.RecordedAt),
        ];

        return Task.FromResult(voices);
    }

    public async Task<IReadOnlyList<PendingVoice>> SendPendingAsync(Guid? bookId = null, CancellationToken cancellationToken = default)
    {
        Guid? authorId = null;
        await _sending.WaitAsync(cancellationToken);
        try
        {
            var waiting = (await ListAsync(bookId)).Where(voice => !voice.IsRejected).ToList();
            if (waiting.Count > 0)
            {
                authorId = await SendAsync(waiting, cancellationToken);
            }
        }
        finally
        {
            _sending.Release();
        }

        var remaining = await ListAsync(bookId);
        return authorId is { } id ? [.. remaining.Where(voice => voice.AuthorId == id)] : remaining;
    }

    public void Dispose() => _sending.Dispose();

    /// <summary>Envoie les vocaux de l'utilisateur connecté, et renvoie son identifiant (null si on n'a pas pu le savoir).</summary>
    private async Task<Guid?> SendAsync(List<PendingVoice> waiting, CancellationToken cancellationToken)
    {
        Guid? authorId = null;
        try
        {
            // Les vocaux d'un autre compte, connecté avant sur ce téléphone, attendent son retour.
            authorId = (await api.GetMeAsync(cancellationToken)).Id;
            foreach (var voice in waiting.Where(voice => voice.AuthorId == authorId))
            {
                await SendAsync(voice, cancellationToken);
            }
        }
        catch (Exception exception) when (IsTemporary(exception, cancellationToken))
        {
            // Pas de réseau, ou l'API ne répond pas : tout reste en attente, on réessaiera.
        }

        return authorId;
    }

    private async Task SendAsync(PendingVoice voice, CancellationToken cancellationToken)
    {
        try
        {
            await using (var recording = File.OpenRead(AudioPath(voice.Id)))
            {
                await api.PutVoiceReactionAsync(voice.BookId, voice.Chapter, voice.Id, voice.Visibility, recording, cancellationToken);
            }

            File.Delete(JsonPath(voice.Id));
            File.Delete(AudioPath(voice.Id));
        }
        catch (ApiException exception) when (IsRefused(exception.StatusCode))
        {
            // L'API ne l'acceptera jamais tel quel : le renvoyer en boucle ne servirait à rien. Il reste sur le téléphone.
            await WriteAsync(voice with { RejectedReason = exception.Message });
        }
        catch (FileNotFoundException)
        {
            await WriteAsync(voice with { RejectedReason = "L'enregistrement de ce vocal est introuvable sur le téléphone." });
        }
    }

    /// <summary>Une requête que l'API refuse pour de bon (400, 404, 409, 413…), par opposition à une panne passagère.</summary>
    private static bool IsRefused(HttpStatusCode status) =>
        (int)status is >= 400 and < 500
        && status is not (HttpStatusCode.Unauthorized or HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests);

    private static bool IsTemporary(Exception exception, CancellationToken cancellationToken) => exception switch
    {
        HttpRequestException or IOException => true,
        ApiException => true,

        // Le délai d'attente du client HTTP, pas une annulation demandée par l'app.
        TaskCanceledException => !cancellationToken.IsCancellationRequested,
        _ => false,
    };

    private async Task WriteAsync(PendingVoice voice)
    {
        var temporaryPath = JsonPath(voice.Id) + ".tmp";
        await File.WriteAllTextAsync(temporaryPath, JsonSerializer.Serialize(voice, JsonOptions));
        File.Move(temporaryPath, JsonPath(voice.Id), overwrite: true);
    }

    private static PendingVoice? Read(string jsonPath)
    {
        try
        {
            return JsonSerializer.Deserialize<PendingVoice>(File.ReadAllText(jsonPath), JsonOptions);
        }
        catch (Exception exception) when (exception is JsonException or IOException)
        {
            return null;
        }
    }

    private string AudioPath(Guid id) => Path.Combine(Directory, id + VoiceRecordings.FileExtension);

    private string JsonPath(Guid id) => Path.Combine(Directory, id + ".json");
}
