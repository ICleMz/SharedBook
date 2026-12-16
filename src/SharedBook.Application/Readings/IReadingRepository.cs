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
}
