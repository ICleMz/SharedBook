using SharedBook.Domain.Users;

namespace SharedBook.Application.Accounts;

/// <summary>Un jeton d'accès de l'API, à joindre à chaque requête. Il est de courte durée.</summary>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Émet les jetons d'accès de l'API.</summary>
public interface IAccessTokenIssuer
{
    AccessToken Issue(UserId userId, DateTimeOffset now);
}
