using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Books;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Infrastructure.Persistence.Converters;

// Les identifiants typés du Domain sont stockés comme de simples colonnes uniqueidentifier.
// Un convertisseur dit à EF Core comment passer de l'un à l'autre, dans les deux sens.

internal sealed class UserIdConverter() : ValueConverter<UserId, Guid>(id => id.Value, value => new UserId(value));

internal sealed class BookIdConverter() : ValueConverter<BookId, Guid>(id => id.Value, value => new BookId(value));

internal sealed class ReadingIdConverter() : ValueConverter<ReadingId, Guid>(id => id.Value, value => new ReadingId(value));

internal sealed class ReactionIdConverter() : ValueConverter<ReactionId, Guid>(id => id.Value, value => new ReactionId(value));

internal sealed class FriendshipIdConverter() : ValueConverter<FriendshipId, Guid>(id => id.Value, value => new FriendshipId(value));

internal sealed class SessionIdConverter() : ValueConverter<SessionId, Guid>(id => id.Value, value => new SessionId(value));
