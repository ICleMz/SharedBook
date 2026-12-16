namespace SharedBook.Application.Common;

/// <summary>
/// Levée quand aucun catalogue de livres ne répond (panne, quota dépassé…).
/// Ce n'est la faute de personne : l'API la traduira en réponse HTTP 503, « réessayez plus tard ».
/// </summary>
public sealed class CatalogUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
