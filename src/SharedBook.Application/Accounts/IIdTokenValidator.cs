using SharedBook.Domain.Accounts;

namespace SharedBook.Application.Accounts;

/// <summary>Une personne telle que le fournisseur de connexion nous la décrit.</summary>
/// <param name="Subject">Son identifiant chez le fournisseur, stable dans le temps.</param>
/// <param name="DisplayName">Son nom, s'il est fourni.</param>
public sealed record ExternalIdentity(LoginProvider Provider, string Subject, string? DisplayName);

/// <summary>
/// Vérifie le jeton d'identité remis à l'app par un fournisseur de connexion (Google, plus tard Apple).
/// Il y a une implémentation par fournisseur : en ajouter un, c'est ajouter une classe.
/// </summary>
public interface IIdTokenValidator
{
    LoginProvider Provider { get; }

    /// <summary>Renvoie l'identité contenue dans le jeton, ou lève une AuthenticationFailedException s'il est invalide.</summary>
    Task<ExternalIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken);
}
