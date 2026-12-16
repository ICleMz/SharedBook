using SharedBook.Domain.Common;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Accounts;

/// <summary>
/// Une session ouverte sur un appareil. L'app la prolonge avec son jeton de rafraîchissement,
/// sans redemander la connexion Google.
/// </summary>
/// <remarks>
/// On ne garde que l'empreinte (hash) du jeton, jamais le jeton lui-même :
/// quelqu'un qui lirait la base ne pourrait pas s'en servir pour ouvrir la session.
/// </remarks>
public sealed class Session
{
    /// <summary>Sans être utilisée pendant cette durée, la session expire.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(60);

    private Session(SessionId id, UserId userId, string refreshTokenHash, DateTimeOffset createdAt)
    {
        Id = id;
        UserId = userId;
        RefreshTokenHash = refreshTokenHash;
        CreatedAt = createdAt;
        ExpiresAt = createdAt + Lifetime;
    }

    public SessionId Id { get; }

    public UserId UserId { get; }

    /// <summary>L'empreinte du jeton de rafraîchissement en cours.</summary>
    public string RefreshTokenHash { get; private set; }

    /// <summary>L'empreinte du jeton précédent, déjà remplacé. S'il resurgit, c'est qu'il a sans doute été volé.</summary>
    public string? PreviousRefreshTokenHash { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset ExpiresAt { get; private set; }

    /// <summary>La date de fermeture de la session (déconnexion, jeton volé), ou null si elle est ouverte.</summary>
    public DateTimeOffset? RevokedAt { get; private set; }

    public static Session Open(UserId userId, string refreshTokenHash, DateTimeOffset now) =>
        new(SessionId.New(), userId, EnsureHash(refreshTokenHash), now);

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && now < ExpiresAt;

    /// <summary>
    /// Remplace le jeton de rafraîchissement par un nouveau, et prolonge la session.
    /// Chaque jeton ne sert donc qu'une fois (« rotation »).
    /// </summary>
    public void Rotate(string newRefreshTokenHash, DateTimeOffset now)
    {
        EnsureHash(newRefreshTokenHash);

        if (!IsActive(now))
        {
            throw new DomainException("Cette session est fermée ou expirée.");
        }

        PreviousRefreshTokenHash = RefreshTokenHash;
        RefreshTokenHash = newRefreshTokenHash;
        ExpiresAt = now + Lifetime;
    }

    /// <summary>Indique si ce jeton est l'ancien, déjà remplacé lors d'une rotation.</summary>
    public bool IsReplacedToken(string refreshTokenHash) => refreshTokenHash == PreviousRefreshTokenHash;

    /// <summary>Ferme la session. Sans effet si elle l'est déjà : on garde la première date de fermeture.</summary>
    public void Revoke(DateTimeOffset now) => RevokedAt ??= now;

    private static string EnsureHash(string refreshTokenHash) =>
        string.IsNullOrWhiteSpace(refreshTokenHash)
            ? throw new DomainException("L'empreinte du jeton de rafraîchissement ne peut pas être vide.")
            : refreshTokenHash;
}
