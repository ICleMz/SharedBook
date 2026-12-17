using SharedBook.Application.Friendships;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>
/// Un lecteur consulte les réactions d'un chapitre, ou de plusieurs à la suite (après une longue session de lecture) :
/// celles dont il a le droit de voir le contenu.
/// </summary>
public sealed record GetChapterReactionsQuery(UserId ViewerId, BookId BookId, int FromChapter, int ToChapter)
{
    /// <summary>Les réactions d'un seul chapitre.</summary>
    public GetChapterReactionsQuery(UserId viewerId, BookId bookId, int chapter)
        : this(viewerId, bookId, chapter, chapter)
    {
    }
}

/// <summary>
/// Une réaction telle qu'on la montre au lecteur, avec le nom de son auteur.
/// <see cref="IsUnheard"/> : un vocal d'ami qu'il n'a pas encore écouté (sa pastille « nouveau »).
/// </summary>
public sealed record ChapterReaction(
    ReactionId Id,
    int Chapter,
    UserId AuthorId,
    string AuthorName,
    ReactionContent Content,
    ReactionVisibility Visibility,
    DateTimeOffset CreatedAt,
    bool IsUnheard = false);

public sealed class GetChapterReactionsHandler(
    IReadingRepository readings,
    IFriendshipRepository friendships,
    IReactionRepository reactions,
    IUserRepository users,
    IVoiceListenRepository listens)
{
    public async Task<IReadOnlyList<ChapterReaction>> HandleAsync(
        GetChapterReactionsQuery query,
        CancellationToken cancellationToken)
    {
        var fromChapter = Math.Max(query.FromChapter, 1);
        if (query.ToChapter < fromChapter)
        {
            return [];
        }

        var viewerReading = await readings.FindAsync(query.ViewerId, query.BookId, cancellationToken);
        var friendIds = await friendships.GetFriendIdsAsync(query.ViewerId, cancellationToken);

        // Deux temps :
        // 1. la base fait un premier tri (ces chapitres, mes amis et moi), pour ne pas charger toutes les réactions ;
        // 2. la règle du Domain tranche, réaction par réaction. Elle reste ainsi écrite à un seul endroit.
        var candidates = await reactions.ListByChaptersAsync(
            query.BookId,
            fromChapter,
            query.ToChapter,
            [query.ViewerId, .. friendIds],
            cancellationToken);

        var visibleReactions = candidates
            .Where(reaction => reaction.IsVisibleTo(
                query.ViewerId,
                viewerReading,
                viewerIsFriendOfAuthor: friendIds.Contains(reaction.AuthorId)))
            .OrderBy(reaction => reaction.Chapter)
            .ThenBy(reaction => reaction.CreatedAt)
            .ToList();

        var authorNames = await users.GetDisplayNamesAsync(
            [.. visibleReactions.Select(reaction => reaction.AuthorId).Distinct()],
            cancellationToken);
        var unheard = await listens.ListUnheardAsync(query.ViewerId, visibleReactions, cancellationToken);

        return
        [
            .. visibleReactions.Select(reaction => new ChapterReaction(
                reaction.Id,
                reaction.Chapter,
                reaction.AuthorId,
                authorNames[reaction.AuthorId],
                reaction.Content,
                reaction.Visibility,
                reaction.CreatedAt,
                unheard.Contains(reaction.Id))),
        ];
    }
}
