using SharedBook.Application.Friendships;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>Un lecteur consulte les réactions d'un chapitre : celles qu'il a le droit de voir.</summary>
public sealed record GetChapterReactionsQuery(UserId ViewerId, BookId BookId, int Chapter);

/// <summary>Une réaction telle qu'on la montre au lecteur, avec le nom de son auteur.</summary>
public sealed record ChapterReaction(
    ReactionId Id,
    UserId AuthorId,
    string AuthorName,
    ReactionContent Content,
    ReactionVisibility Visibility,
    DateTimeOffset CreatedAt);

public sealed class GetChapterReactionsHandler(
    IReadingRepository readings,
    IFriendshipRepository friendships,
    IReactionRepository reactions,
    IUserRepository users)
{
    public async Task<IReadOnlyList<ChapterReaction>> HandleAsync(
        GetChapterReactionsQuery query,
        CancellationToken cancellationToken)
    {
        var viewerReading = await readings.FindAsync(query.ViewerId, query.BookId, cancellationToken);
        var friendIds = await friendships.GetFriendIdsAsync(query.ViewerId, cancellationToken);

        // Deux temps :
        // 1. la base fait un premier tri (ce chapitre, mes amis et moi), pour ne pas charger toutes les réactions ;
        // 2. la règle du Domain tranche, réaction par réaction. Elle reste ainsi écrite à un seul endroit.
        var candidates = await reactions.ListByChapterAsync(
            query.BookId,
            query.Chapter,
            [query.ViewerId, .. friendIds],
            cancellationToken);

        var visibleReactions = candidates
            .Where(reaction => reaction.IsVisibleTo(
                query.ViewerId,
                viewerReading,
                viewerIsFriendOfAuthor: friendIds.Contains(reaction.AuthorId)))
            .OrderBy(reaction => reaction.CreatedAt)
            .ToList();

        var authorNames = await users.GetDisplayNamesAsync(
            [.. visibleReactions.Select(reaction => reaction.AuthorId).Distinct()],
            cancellationToken);

        return
        [
            .. visibleReactions.Select(reaction => new ChapterReaction(
                reaction.Id,
                reaction.AuthorId,
                authorNames[reaction.AuthorId],
                reaction.Content,
                reaction.Visibility,
                reaction.CreatedAt)),
        ];
    }
}
