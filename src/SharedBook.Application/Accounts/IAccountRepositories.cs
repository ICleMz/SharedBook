using SharedBook.Domain.Accounts;

namespace SharedBook.Application.Accounts;

/// <summary>L'accès aux liens entre les comptes et les fournisseurs de connexion.</summary>
public interface IExternalLoginRepository
{
    Task<ExternalLogin?> FindAsync(LoginProvider provider, string subject, CancellationToken cancellationToken);

    void Add(ExternalLogin login);
}

/// <summary>L'accès aux sessions.</summary>
public interface ISessionRepository
{
    /// <summary>La session dont le jeton en cours, ou le jeton précédent, a cette empreinte.</summary>
    Task<Session?> FindByRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken);

    void Add(Session session);
}
