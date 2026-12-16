namespace SharedBook.Domain.Common;

/// <summary>
/// Levée quand une règle métier n'est pas respectée, par exemple terminer un chapitre déjà terminé.
/// La couche Api la traduira plus tard en réponse HTTP compréhensible par l'app.
/// </summary>
public sealed class DomainException(string message) : Exception(message);
