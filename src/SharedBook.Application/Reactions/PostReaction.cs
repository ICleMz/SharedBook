using SharedBook.Application.Common;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>
/// Un lecteur réagit à un chapitre. Sans visibilité précisée, on prend celle qu'il a choisie par défaut.
/// </summary>
public sealed record PostReactionCommand(
    UserId AuthorId,
    BookId BookId,
    int Chapter,
    ReactionContent Content,
    ReactionVisibility? Visibility = null);

public sealed class PostReactionHandler(
    IUserRepository users,
    IReadingRepository readings,
    IReactionRepository reactions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    public async Task<ReactionId> HandleAsync(PostReactionCommand command, CancellationToken cancellationToken)
    {
        // On ne réagit qu'à un livre commencé : c'est la lecture qui dit à quels chapitres on peut réagir.
        var reading = await readings.GetAsync(command.AuthorId, command.BookId, cancellationToken);
        var visibility = command.Visibility ?? await GetDefaultVisibilityAsync(command.AuthorId, cancellationToken);

        var reaction = Reaction.Create(reading, command.Chapter, command.Content, visibility, timeProvider.GetUtcNow());
        reactions.Add(reaction);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reaction.Id;
    }

    private async Task<ReactionVisibility> GetDefaultVisibilityAsync(UserId userId, CancellationToken cancellationToken)
    {
        var user = await users.FindAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Cet utilisateur n'existe pas.");

        return user.DefaultVisibility;
    }
}
