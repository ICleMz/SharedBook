using SharedBook.Application.Friendships;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Reactions;

/// <summary>
/// Un lecteur regarde ce qui l'attend plus loin dans le livre : les réactions de ses amis
/// placées après le dernier chapitre qu'il a terminé, selon son mode de lecture.
/// </summary>
public sealed record GetUpcomingReactionsQuery(UserId ViewerId, BookId BookId);

/// <summary>
/// Une réaction placée plus loin que le lecteur. En mode Repères, on ne sait que l'auteur, le chapitre,
/// et s'il s'agit d'un vocal : <see cref="Content"/> et <see cref="CreatedAt"/> restent vides.
/// En mode Tout voir, ils sont remplis, et <see cref="IsUnheard"/> signale un vocal pas encore écouté.
/// </summary>
public sealed record UpcomingReaction(
    ReactionId Id,
    int Chapter,
    UserId AuthorId,
    string AuthorName,
    bool IsVoice,
    ReactionContent? Content,
    DateTimeOffset? CreatedAt,
    bool IsUnheard = false);

public sealed class GetUpcomingReactionsHandler(
    IReadingRepository readings,
    IFriendshipRepository friendships,
    IReactionRepository reactions,
    IUserRepository users,
    IVoiceListenRepository listens)
{
    public async Task<IReadOnlyList<UpcomingReaction>> HandleAsync(
        GetUpcomingReactionsQuery query,
        CancellationToken cancellationToken)
    {
        var reading = await readings.GetAsync(query.ViewerId, query.BookId, cancellationToken);

        // Un livre terminé n'a plus rien devant lui : toutes ses réactions sont débloquées.
        var friendIds = await friendships.GetFriendIdsAsync(query.ViewerId, cancellationToken);
        if (reading.IsFinished || friendIds.Count == 0)
        {
            return [];
        }

        var candidates = await reactions.ListByChaptersAsync(
            query.BookId,
            reading.LastFinishedChapter + 1,
            int.MaxValue,
            friendIds,
            cancellationToken);

        // Ce que le lecteur peut en voir, c'est le Domain qui le dit : rien, un repère, ou tout.
        // Les candidates ne viennent que de ses amis (et pas de lui : ses propres réactions ne l'attendent pas).
        var disclosed = candidates
            .Select(reaction => (Reaction: reaction, Disclosure: reaction.DisclosureTo(
                query.ViewerId,
                reading,
                viewerIsFriendOfAuthor: true)))
            .Where(item => item.Disclosure != ReactionDisclosure.Hidden)
            .OrderBy(item => item.Reaction.Chapter)
            .ThenBy(item => item.Reaction.CreatedAt)
            .ToList();

        var authorNames = await users.GetDisplayNamesAsync(
            [.. disclosed.Select(item => item.Reaction.AuthorId).Distinct()],
            cancellationToken);

        // Un repère ne dit rien de plus que « un vocal » : la pastille ne concerne que les vocaux qu'on peut écouter.
        var unheard = await listens.ListUnheardAsync(
            query.ViewerId,
            disclosed.Where(item => item.Disclosure == ReactionDisclosure.Full).Select(item => item.Reaction),
            cancellationToken);

        return
        [
            .. disclosed.Select(item =>
            {
                var reaction = item.Reaction;
                var isFull = item.Disclosure == ReactionDisclosure.Full;

                return new UpcomingReaction(
                    reaction.Id,
                    reaction.Chapter,
                    reaction.AuthorId,
                    authorNames[reaction.AuthorId],
                    reaction.IsVoice,
                    isFull ? reaction.Content : null,
                    isFull ? reaction.CreatedAt : null,
                    unheard.Contains(reaction.Id));
            }),
        ];
    }
}
