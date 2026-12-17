using SharedBook.Application.Common;
using SharedBook.Application.Users;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;

namespace SharedBook.Application.Accounts;

/// <summary>L'app envoie le jeton d'identité que le fournisseur (Google, Apple) lui a remis.</summary>
/// <param name="DisplayName">
/// Le nom que l'app a reçu à côté du jeton, s'il y en a un. Apple ne met jamais le nom dans son jeton : il ne le donne
/// qu'une fois, à l'app, lors de la toute première connexion. Il ne sert qu'à nommer un compte qu'on crée.
/// </param>
public sealed record SignInCommand(LoginProvider Provider, string IdToken, string? DisplayName = null);

/// <summary>
/// Connecte quelqu'un avec son compte Google ou Apple. À la première connexion, le compte SharedBook est créé.
/// Une session est ouverte pour l'appareil, et l'API remet ses propres jetons.
/// </summary>
public sealed class SignInHandler(
    IEnumerable<IIdTokenValidator> idTokenValidators,
    IExternalLoginRepository externalLogins,
    IUserRepository users,
    ISessionRepository sessions,
    IAccessTokenIssuer accessTokens,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
{
    /// <summary>Le nom donné au compte si le fournisseur n'en transmet pas. Il reste modifiable.</summary>
    public const string DefaultDisplayName = "Lecteur";

    public async Task<AuthTokens> HandleAsync(SignInCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.IdToken))
        {
            throw new AuthenticationFailedException("Le jeton de connexion est manquant.");
        }

        var validator = idTokenValidators.SingleOrDefault(validator => validator.Provider == command.Provider)
            ?? throw new AuthenticationFailedException($"La connexion avec {command.Provider} n'est pas prise en charge.");

        // C'est ici qu'on vérifie que le jeton vient bien du fournisseur, et qu'il a été émis pour notre app.
        var identity = await validator.ValidateAsync(command.IdToken, cancellationToken);
        var now = timeProvider.GetUtcNow();

        // Le nom du jeton fait foi ; sinon, celui que l'app a reçu à côté (Apple).
        if (string.IsNullOrWhiteSpace(identity.DisplayName) && !string.IsNullOrWhiteSpace(command.DisplayName))
        {
            identity = identity with { DisplayName = command.DisplayName };
        }

        var login = await externalLogins.FindAsync(identity.Provider, identity.Subject, cancellationToken);
        var userId = login?.UserId ?? CreateAccount(identity, now);

        var (refreshToken, refreshTokenHash) = RefreshTokens.Generate();
        var session = Session.Open(userId, refreshTokenHash, now);
        sessions.Add(session);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return AuthTokens.For(accessTokens.Issue(userId, now), refreshToken, session);
    }

    /// <summary>Première connexion : on crée le compte et on le relie à l'identité du fournisseur.</summary>
    private UserId CreateAccount(ExternalIdentity identity, DateTimeOffset now)
    {
        var user = User.Create(DisplayNameFrom(identity));
        users.Add(user);
        externalLogins.Add(ExternalLogin.Link(user.Id, identity.Provider, identity.Subject, now));
        return user.Id;
    }

    // On ne garde que le nom, pas l'adresse email : SharedBook n'en a pas besoin.
    private static string DisplayNameFrom(ExternalIdentity identity)
    {
        var name = identity.DisplayName?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return DefaultDisplayName;
        }

        if (name.Length <= User.DisplayNameMaxLength)
        {
            return name;
        }

        // Un nom trop long est coupé, sans casser un caractère écrit sur deux positions (un emoji, par exemple).
        var length = char.IsHighSurrogate(name[User.DisplayNameMaxLength - 1])
            ? User.DisplayNameMaxLength - 1
            : User.DisplayNameMaxLength;
        return name[..length].TrimEnd();
    }
}
