using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>
/// Un lecteur publie un vocal à un chapitre. L'identifiant vient de l'app, qui le choisit dès l'enregistrement :
/// si le réseau coupe avant la réponse, elle renverra le même vocal, et il ne doit pas être publié deux fois.
/// </summary>
/// <param name="Recording">Le fichier audio (AAC dans un fichier MP4). Le flux doit permettre de se déplacer (Seek).</param>
public sealed record PostVoiceReactionCommand(
    UserId AuthorId,
    BookId BookId,
    int Chapter,
    ReactionId ReactionId,
    Stream Recording,
    ReactionVisibility? Visibility = null);

/// <summary>Le vocal publié. <see cref="Created"/> est faux quand ce vocal était déjà arrivé (envoi rejoué).</summary>
public sealed record PostedVoiceReaction(ReactionId Id, bool Created);

public sealed class PostVoiceReactionHandler(
    IUserRepository users,
    IReadingRepository readings,
    IReactionRepository reactions,
    IVoiceStore voices,
    IVoiceRecordingReader recordingReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<PostedVoiceReaction> HandleAsync(PostVoiceReactionCommand command, CancellationToken cancellationToken)
    {
        var existing = await reactions.FindAsync(command.ReactionId, cancellationToken);
        if (existing is not null)
        {
            return IsSameVoice(existing, command)
                ? new PostedVoiceReaction(existing.Id, Created: false)
                : throw new ConflictException("Cet identifiant de réaction est déjà pris.");
        }

        var reading = await readings.GetAsync(command.AuthorId, command.BookId, cancellationToken);
        var visibility = command.Visibility ?? await users.GetDefaultVisibilityAsync(command.AuthorId, cancellationToken);

        // La durée vient du fichier, pas de l'app : c'est elle que le Domain vérifie (3 minutes au plus).
        var duration = recordingReader.ReadDuration(command.Recording)
            ?? throw new InvalidInputException("Ce fichier n'est pas un enregistrement audio lisible (AAC, fichier .m4a).");

        var reaction = Reaction.Create(
            reading,
            command.Chapter,
            new VoiceContent(duration),
            visibility,
            timeProvider.GetUtcNow(),
            command.ReactionId);

        // Le fichier d'abord, la réaction ensuite : une réaction ne doit jamais exister sans son fichier.
        command.Recording.Position = 0;
        await voices.SaveAsync(reaction.Id, command.Recording, cancellationToken);

        reactions.Add(reaction);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            // La réaction n'a pas été enregistrée : son fichier ne servirait à rien.
            await voices.DeleteAsync(reaction.Id, CancellationToken.None);
            throw;
        }

        return new PostedVoiceReaction(reaction.Id, Created: true);
    }

    private static bool IsSameVoice(Reaction existing, PostVoiceReactionCommand command) =>
        existing.IsVoice
        && existing.AuthorId == command.AuthorId
        && existing.BookId == command.BookId
        && existing.Chapter == command.Chapter;
}
