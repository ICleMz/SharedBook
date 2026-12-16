using SharedBook.Application.Common;

namespace SharedBook.Application.Tests.Fakes;

/// <summary>
/// Compte les enregistrements. On détecte ainsi un cas d'usage qui oublie d'enregistrer,
/// ou qui enregistre alors qu'une règle a été enfreinte.
/// </summary>
internal sealed class FakeUnitOfWork : IUnitOfWork
{
    public int SaveCount { get; private set; }

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
