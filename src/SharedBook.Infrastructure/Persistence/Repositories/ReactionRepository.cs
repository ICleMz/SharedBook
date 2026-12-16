using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Reactions;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class ReactionRepository(SharedBookDbContext dbContext) : IReactionRepository
{
    public void Add(Reaction reaction) => dbContext.Reactions.Add(reaction);

    // Profite de l'index (BookId, Chapter) de la table Reactions.
    public async Task<IReadOnlyList<Reaction>> ListByChapterAsync(
        BookId bookId,
        int chapter,
        IReadOnlyCollection<UserId> authorIds,
        CancellationToken cancellationToken) =>
        await dbContext.Reactions
            .Where(reaction => reaction.BookId == bookId
                && reaction.Chapter == chapter
                && authorIds.Contains(reaction.AuthorId))
            .ToListAsync(cancellationToken);
}
