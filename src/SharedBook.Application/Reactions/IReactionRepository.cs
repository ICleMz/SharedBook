using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>L'accès aux réactions.</summary>
public interface IReactionRepository
{
    void Add(Reaction reaction);

    Task<Reaction?> FindAsync(ReactionId id, CancellationToken cancellationToken);

    /// <summary>
    /// Les réactions de ces auteurs placées dans ce livre, du chapitre <paramref name="fromChapter"/>
    /// au chapitre <paramref name="toChapter"/> inclus, dans n'importe quel ordre.
    /// </summary>
    Task<IReadOnlyList<Reaction>> ListByChaptersAsync(
        BookId bookId,
        int fromChapter,
        int toChapter,
        IReadOnlyCollection<UserId> authorIds,
        CancellationToken cancellationToken);
}
