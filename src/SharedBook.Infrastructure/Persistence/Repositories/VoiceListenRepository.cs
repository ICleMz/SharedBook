using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Reactions;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Repositories;

internal sealed class VoiceListenRepository(SharedBookDbContext dbContext) : IVoiceListenRepository
{
    public void Add(VoiceListen listen) => dbContext.VoiceListens.Add(listen);

    // Profite de la clé (ListenerId, ReactionId).
    public async Task<IReadOnlySet<ReactionId>> ListListenedAsync(
        UserId listenerId,
        IReadOnlyCollection<ReactionId> reactionIds,
        CancellationToken cancellationToken) =>
        (await dbContext.VoiceListens
            .Where(listen => listen.ListenerId == listenerId && reactionIds.Contains(listen.ReactionId))
            .Select(listen => listen.ReactionId)
            .ToListAsync(cancellationToken))
        .ToHashSet();
}
