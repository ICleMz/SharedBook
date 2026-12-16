namespace SharedBook.Application.Common;

/// <summary>
/// Levée quand une demande entre en conflit avec ce qui existe déjà, par exemple commencer un livre déjà commencé.
/// L'API la traduira en réponse HTTP 409.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
