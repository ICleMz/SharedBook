using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Reactions;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class ReactionRepository(SharedBookDbContext dbContext) : IReactionRepository
{
    public void Add(Reaction reaction) => dbContext.Reactions.Add(reaction);

    public async Task<Reaction?> FindAsync(ReactionId id, CancellationToken cancellationToken) =>
        await dbContext.Reactions.FindAsync([id], cancellationToken);

    // Profite de l'index (BookId, Chapter) de la table Reactions.
    public async Task<IReadOnlyList<Reaction>> ListByChaptersAsync(
        BookId bookId,
        int fromChapter,
        int toChapter,
        IReadOnlyCollection<UserId> authorIds,
        CancellationToken cancellationToken) =>
        await dbContext.Reactions
            .Where(reaction => reaction.BookId == bookId
                && reaction.Chapter >= fromChapter
                && reaction.Chapter <= toChapter
                && authorIds.Contains(reaction.AuthorId))
            .ToListAsync(cancellationToken);
}
