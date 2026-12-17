namespace SharedBook.Application.Common;

/// <summary>
/// Levée quand ce qu'on envoie est inutilisable, par exemple un vocal dont le fichier n'est pas un enregistrement audio.
/// L'API la traduira en réponse HTTP 400.
/// </summary>
public sealed class InvalidInputException(string message) : Exception(message);
