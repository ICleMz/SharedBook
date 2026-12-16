namespace SharedBook.Application.Common;

/// <summary>
/// Enregistre en une seule fois tout ce qu'un cas d'usage a modifié : soit tout est enregistré, soit rien.
/// </summary>
/// <remarks>
/// Les dépôts ajoutent ou modifient des objets en mémoire ; rien n'est écrit en base
/// tant que le cas d'usage n'a pas appelé <see cref="SaveChangesAsync"/>.
/// </remarks>
public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
