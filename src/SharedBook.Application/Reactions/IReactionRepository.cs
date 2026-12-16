using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>L'accès aux réactions.</summary>
public interface IReactionRepository
{
    void Add(Reaction reaction);

    /// <summary>Les réactions placées à ce chapitre de ce livre par ces auteurs, dans n'importe quel ordre.</summary>
    Task<IReadOnlyList<Reaction>> ListByChapterAsync(
        BookId bookId,
        int chapter,
        IReadOnlyCollection<UserId> authorIds,
        CancellationToken cancellationToken);
}
