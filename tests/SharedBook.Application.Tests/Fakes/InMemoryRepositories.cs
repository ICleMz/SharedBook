using SharedBook.Application.Books;
using SharedBook.Application.Friendships;
using SharedBook.Application.Reactions;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Books;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Tests.Fakes;

// Des « fakes » : de vraies implémentations des interfaces, mais en mémoire, dans une simple liste.
// On les préfère ici aux bibliothèques de « mocks » : les tests vérifient l'état final (la lecture
// est-elle enregistrée ?) plutôt que la suite exacte des appels, et restent lisibles sans outil.
// Les listes Items sont publiques pour que les tests puissent préparer les données et vérifier le résultat.

internal sealed class InMemoryBookRepository : IBookRepository
{
    public List<Book> Items { get; } = [];

    /// <summary>Ajoute un livre et le renvoie : pratique pour préparer un test en une ligne.</summary>
    public Book Add(Book book)
    {
        Items.Add(book);
        return book;
    }

    void IBookRepository.Add(Book book) => Add(book);

    public Task<bool> ExistsAsync(BookId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.Exists(book => book.Id == id));

    public Task<Book?> FindAsync(BookId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(book => book.Id == id));

    public Task<IReadOnlyList<Book>> ListAsync(IReadOnlyCollection<BookId> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Book>>([.. Items.Where(book => ids.Contains(book.Id))]);

    public Task<Book?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(book => book.HasEdition(isbn)));

    public Task<Book?> FindByWorkKeyAsync(WorkKey workKey, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(book => book.WorkKey == workKey));

    public Task<IReadOnlyDictionary<Isbn, BookId>> GetIdsByIsbnAsync(
        IReadOnlyCollection<Isbn> isbns,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<Isbn, BookId>>(Items
            .SelectMany(book => book.Editions, (book, edition) => (edition.Isbn, book.Id))
            .Where(edition => isbns.Contains(edition.Isbn))
            .ToDictionary(edition => edition.Isbn, edition => edition.Id));

    public Task<IReadOnlyDictionary<WorkKey, BookId>> GetIdsByWorkKeyAsync(
        IReadOnlyCollection<WorkKey> workKeys,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<WorkKey, BookId>>(Items
            .Where(book => book.WorkKey is not null && workKeys.Contains(book.WorkKey))
            .ToDictionary(book => book.WorkKey!, book => book.Id));
}

internal sealed class InMemoryUserRepository : IUserRepository
{
    public List<User> Items { get; } = [];

    /// <summary>Ajoute un utilisateur et le renvoie : pratique pour préparer un test en une ligne.</summary>
    public User Add(User user)
    {
        Items.Add(user);
        return user;
    }

    void IUserRepository.Add(User user) => Add(user);

    public Task<User?> FindAsync(UserId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(user => user.Id == id));

    public Task<User?> FindByFriendCodeAsync(FriendCode friendCode, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(user => user.FriendCode == friendCode));

    public Task<IReadOnlyDictionary<UserId, string>> GetDisplayNamesAsync(
        IReadOnlyCollection<UserId> ids,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<UserId, string>>(Items
            .Where(user => ids.Contains(user.Id))
            .ToDictionary(user => user.Id, user => user.DisplayName));
}

internal sealed class InMemoryReadingRepository : IReadingRepository
{
    public List<Reading> Items { get; } = [];

    public Task<Reading?> FindAsync(UserId readerId, BookId bookId, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(reading => reading.UserId == readerId && reading.BookId == bookId));

    public Task<IReadOnlyList<Reading>> ListByReaderAsync(UserId readerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Reading>>([.. Items.Where(reading => reading.UserId == readerId)]);

    public Task<IReadOnlyList<Reading>> ListAsync(
        IReadOnlyCollection<UserId> readerIds,
        IReadOnlyCollection<BookId> bookIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Reading>>(
            [.. Items.Where(reading => readerIds.Contains(reading.UserId) && bookIds.Contains(reading.BookId))]);

    public Task<IReadOnlyDictionary<BookId, RatingSummary>> GetRatingSummariesAsync(
        IReadOnlyCollection<BookId> bookIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<BookId, RatingSummary>>(Items
            .Where(reading => bookIds.Contains(reading.BookId) && reading.Rating is not null)
            .GroupBy(reading => reading.BookId)
            .ToDictionary(group => group.Key, group => RatingSummary.From([.. group.Select(reading => reading.Rating!)])));

    public void Add(Reading reading) => Items.Add(reading);
}

internal sealed class InMemoryReactionRepository : IReactionRepository
{
    public List<Reaction> Items { get; } = [];

    public void Add(Reaction reaction) => Items.Add(reaction);

    public Task<Reaction?> FindAsync(ReactionId id, CancellationToken cancellationToken) =>
        Task.FromResult(Items.FirstOrDefault(reaction => reaction.Id == id));

    public Task<IReadOnlyList<Reaction>> ListByChaptersAsync(
        BookId bookId,
        int fromChapter,
        int toChapter,
        IReadOnlyCollection<UserId> authorIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Reaction>>(Items
            .Where(reaction => reaction.BookId == bookId
                && reaction.Chapter >= fromChapter
                && reaction.Chapter <= toChapter
                && authorIds.Contains(reaction.AuthorId))
            .ToList());
}

internal sealed class InMemoryFriendshipRepository : IFriendshipRepository
{
    public List<Friendship> Items { get; } = [];

    /// <summary>Rend deux utilisateurs amis : l'un envoie la demande, l'autre l'accepte.</summary>
    public void AddFriends(UserId user, UserId otherUser)
    {
        var friendship = Friendship.Request(user, otherUser, TestData.Now);
        friendship.Accept(otherUser, TestData.Now);
        Items.Add(friendship);
    }

    public Task<IReadOnlySet<UserId>> GetFriendIdsAsync(UserId userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<UserId>>(Items
            .Where(friendship => friendship.Status == FriendshipStatus.Accepted
                && (friendship.RequesterId == userId || friendship.AddresseeId == userId))
            .Select(friendship => friendship.RequesterId == userId ? friendship.AddresseeId : friendship.RequesterId)
            .ToHashSet());

    public Task<Friendship?> FindBetweenAsync(UserId user, UserId otherUser, CancellationToken cancellationToken) =>
        Task.FromResult(Items.SingleOrDefault(friendship => friendship.IsBetween(user, otherUser)));

    public Task<IReadOnlyList<Friendship>> ListForUserAsync(UserId userId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Friendship>>(
            [.. Items.Where(friendship => friendship.RequesterId == userId || friendship.AddresseeId == userId)]);

    public void Add(Friendship friendship) => Items.Add(friendship);

    public void Remove(Friendship friendship) => Items.Remove(friendship);
}

internal sealed class InMemoryVoiceListenRepository : IVoiceListenRepository
{
    public List<VoiceListen> Items { get; } = [];

    public void Add(VoiceListen listen) => Items.Add(listen);

    public Task<IReadOnlySet<ReactionId>> ListListenedAsync(
        UserId listenerId,
        IReadOnlyCollection<ReactionId> reactionIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlySet<ReactionId>>(Items
            .Where(listen => listen.ListenerId == listenerId && reactionIds.Contains(listen.ReactionId))
            .Select(listen => listen.ReactionId)
            .ToHashSet());
}
