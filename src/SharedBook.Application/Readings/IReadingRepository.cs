using SharedBook.Application.Common;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Readings;

/// <summary>L'accès aux lectures. Un utilisateur a au plus une lecture par livre.</summary>
public interface IReadingRepository
{
    /// <summary>La lecture de ce livre par cet utilisateur, ou null s'il ne l'a pas commencé.</summary>
    Task<Reading?> FindAsync(UserId readerId, BookId bookId, CancellationToken cancellationToken);

    /// <summary>Toutes les lectures de ce lecteur, en cours et terminées.</summary>
    Task<IReadOnlyList<Reading>> ListByReaderAsync(UserId readerId, CancellationToken cancellationToken);

    /// <summary>Les lectures de ces livres par ces lecteurs (par exemple : qui, parmi mes amis, lit mes livres ?).</summary>
    Task<IReadOnlyList<Reading>> ListAsync(
        IReadOnlyCollection<UserId> readerIds,
        IReadOnlyCollection<BookId> bookIds,
        CancellationToken cancellationToken);

    /// <summary>
    /// Les notes de ces livres, résumées : combien, et leur moyenne quand il y en a assez.
    /// Un livre sans aucune note n'apparaît pas dans le dictionnaire.
    /// </summary>
    Task<IReadOnlyDictionary<BookId, RatingSummary>> GetRatingSummariesAsync(
        IReadOnlyCollection<BookId> bookIds,
        CancellationToken cancellationToken);

    void Add(Reading reading);
}

internal static class ReadingRepositoryExtensions
{
    /// <summary>Comme <see cref="IReadingRepository.FindAsync"/>, mais une lecture absente est une erreur.</summary>
    public static async Task<Reading> GetAsync(
        this IReadingRepository readings,
        UserId readerId,
        BookId bookId,
        CancellationToken cancellationToken) =>
        await readings.FindAsync(readerId, bookId, cancellationToken)
        ?? throw new NotFoundException("Ce livre n'a pas encore été commencé.");

    /// <summary>Le résumé des notes d'un seul livre.</summary>
    public static async Task<RatingSummary> GetRatingSummaryAsync(
        this IReadingRepository readings,
        BookId bookId,
        CancellationToken cancellationToken) =>
        (await readings.GetRatingSummariesAsync([bookId], cancellationToken)).GetValueOrDefault(bookId, RatingSummary.None);
}
