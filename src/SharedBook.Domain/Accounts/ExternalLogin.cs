using SharedBook.Domain.Common;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Accounts;

/// <summary>
/// Relie un compte SharedBook à une identité chez un fournisseur de connexion (Google aujourd'hui, Apple demain).
/// Un compte peut en avoir plusieurs ; une identité ne mène qu'à un seul compte.
/// </summary>
public sealed class ExternalLogin
{
    public const int SubjectMaxLength = 255;

    private ExternalLogin(LoginProvider provider, string subject, UserId userId, DateTimeOffset linkedAt)
    {
        Provider = provider;
        Subject = subject;
        UserId = userId;
        LinkedAt = linkedAt;
    }

    public LoginProvider Provider { get; }

    /// <summary>
    /// L'identifiant de la personne chez le fournisseur (« sub » dans le jeton Google).
    /// Il ne change jamais, contrairement à l'adresse email.
    /// </summary>
    public string Subject { get; }

    public UserId UserId { get; }

    public DateTimeOffset LinkedAt { get; }

    public static ExternalLogin Link(UserId userId, LoginProvider provider, string subject, DateTimeOffset now)
    {
        if (!Enum.IsDefined(provider))
        {
            throw new ArgumentOutOfRangeException(nameof(provider), provider, "Fournisseur de connexion inconnu.");
        }

        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new DomainException("L'identifiant chez le fournisseur de connexion ne peut pas être vide.");
        }

        if (subject.Length > SubjectMaxLength)
        {
            throw new DomainException(
                $"L'identifiant chez le fournisseur de connexion ne peut pas dépasser {SubjectMaxLength} caractères.");
        }

        return new ExternalLogin(provider, subject, userId, now);
    }
}
