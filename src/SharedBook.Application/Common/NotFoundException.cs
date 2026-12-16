namespace SharedBook.Application.Common;

/// <summary>
/// Levée quand un cas d'usage ne trouve pas ce qu'on lui demande : un livre, une lecture…
/// L'API la traduira en réponse HTTP 404.
/// </summary>
public sealed class NotFoundException(string message) : Exception(message);
