namespace SharedBook.Application.Common;

/// <summary>
/// Levée quand une connexion est refusée : jeton Google invalide, session fermée ou expirée…
/// L'API la traduira en réponse HTTP 401.
/// </summary>
public sealed class AuthenticationFailedException(string message) : Exception(message);
