using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using SharedBook.Application.Reactions;
using SharedBook.Domain.Reactions;

namespace SharedBook.Infrastructure.Voices;

/// <summary>
/// Les vocaux dans Azure Blob Storage (l'émulateur Azurite en local) : un fichier par réaction, « {id}.m4a »,
/// dans le conteneur « voices ».
/// </summary>
internal sealed class BlobVoiceStore(BlobContainerClient container) : IVoiceStore
{
    private const string ContentType = "audio/mp4";

    // Le conteneur est créé au premier vocal s'il n'existe pas encore (une base de test neuve, par exemple).
    private volatile bool _containerExists;

    public async Task SaveAsync(ReactionId reactionId, Stream recording, CancellationToken cancellationToken)
    {
        if (!_containerExists)
        {
            await container.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
            _containerExists = true;
        }

        await BlobFor(reactionId).UploadAsync(
            recording,
            new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = ContentType } },
            cancellationToken);
    }

    public async Task<Stream?> OpenAsync(ReactionId reactionId, CancellationToken cancellationToken)
    {
        try
        {
            var download = await BlobFor(reactionId).DownloadStreamingAsync(cancellationToken: cancellationToken);
            return download.Value.Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(ReactionId reactionId, CancellationToken cancellationToken) =>
        await BlobFor(reactionId).DeleteIfExistsAsync(cancellationToken: cancellationToken);

    private BlobClient BlobFor(ReactionId reactionId) => container.GetBlobClient($"{reactionId.Value}.m4a");
}
