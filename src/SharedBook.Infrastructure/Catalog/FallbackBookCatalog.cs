using Microsoft.Extensions.Logging;
using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Domain.Books;

namespace SharedBook.Infrastructure.Catalog;

/// <summary>
/// Interroge les catalogues l'un après l'autre, dans l'ordre où ils ont été enregistrés :
/// le premier qui trouve quelque chose l'emporte. Une panne n'arrête pas la recherche, on passe au suivant ;
/// si aucun ne répond, on le dit. Pour un ISBN, les catalogues se complètent : si celui qui a trouvé l'édition
/// ne connaît pas son œuvre (Google Books ne la connaît jamais), on la demande aux suivants.
/// </summary>
internal sealed partial class FallbackBookCatalog(
    IEnumerable<IBookCatalogSource> sources,
    ILogger<FallbackBookCatalog> logger) : IBookCatalog
{
    public Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken) =>
        AskInTurnAsync<IReadOnlyList<CatalogBook>>(
            source => source.SearchAsync(text, cancellationToken),
            isFound: books => books.Count > 0,
            nothingFound: [],
            cancellationToken);

    /// <summary>
    /// Le premier catalogue qui connaît l'édition donne ses informations (titre, auteurs, résumé, couverture).
    /// S'il ne connaît pas son œuvre, les suivants sont interrogés pour elle seule. Sans réponse, le livre restera
    /// sans œuvre : il ne sera pas regroupé avec ses autres éditions, mais on pourra le lire et y réagir.
    /// </summary>
    public async Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken)
    {
        CatalogBook? book = null;
        var someoneAnswered = false;
        Exception? lastFailure = null;

        foreach (var source in sources.Where(source => source.IsEnabled))
        {
            try
            {
                var found = await source.FindByIsbnAsync(isbn, cancellationToken);
                someoneAnswered = true;

                book ??= found;
                if (book is not null && (book.WorkKey ?? found?.WorkKey) is { } workKey)
                {
                    return book with { WorkKey = workKey };
                }
            }
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                LogSourceFailed(logger, exception, source.Name);
                lastFailure = exception;
            }
        }

        return someoneAnswered
            ? book
            : throw new CatalogUnavailableException(
                "Aucun catalogue de livres ne répond pour l'instant. Réessayez dans quelques instants.",
                lastFailure);
    }

    private async Task<T> AskInTurnAsync<T>(
        Func<IBookCatalogSource, Task<T>> ask,
        Func<T, bool> isFound,
        T nothingFound,
        CancellationToken cancellationToken)
    {
        var someoneAnswered = false;
        Exception? lastFailure = null;

        foreach (var source in sources.Where(source => source.IsEnabled))
        {
            try
            {
                var result = await ask(source);
                someoneAnswered = true;
                if (isFound(result))
                {
                    return result;
                }
            }
            // Un service extérieur peut échouer de mille façons (réseau, quota, délai dépassé, réponse illisible) :
            // toutes mènent au catalogue suivant. Seule l'annulation demandée par l'appelant arrête tout.
            catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
            {
                LogSourceFailed(logger, exception, source.Name);
                lastFailure = exception;
            }
        }

        return someoneAnswered
            ? nothingFound
            : throw new CatalogUnavailableException(
                "Aucun catalogue de livres ne répond pour l'instant. Réessayez dans quelques instants.",
                lastFailure);
    }

    // Un message de journal déclaré une fois, et généré à la compilation : plus rapide qu'un appel à LogWarning.
    [LoggerMessage(Level = LogLevel.Warning, Message = "Le catalogue {Catalog} n'a pas répondu ; on passe au suivant.")]
    private static partial void LogSourceFailed(ILogger logger, Exception exception, string catalog);
}
