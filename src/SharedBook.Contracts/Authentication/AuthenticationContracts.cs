namespace SharedBook.Contracts.Authentication;

/// <summary>Envoyé par l'app après la connexion Google : le jeton d'identité que Google lui a remis.</summary>
public sealed record SignInWithGoogleRequest(string IdToken);

/// <summary>
/// Envoyé par l'app après « Se connecter avec Apple » : le jeton d'identité d'Apple, et le nom de la personne quand
/// Apple l'a donné (seulement à la toute première connexion : il n'est jamais dans le jeton).
/// </summary>
public sealed record SignInWithAppleRequest(string IdToken, string? DisplayName = null);

/// <summary>
/// La connexion de développement : un simple nom (« Léa »), sans Google. Disponible seulement quand l'API tourne
/// en développement, sur le PC.
/// </summary>
public sealed record DevelopmentSignInRequest(string DisplayName);

/// <summary>Envoyé par l'app quand son jeton d'accès a expiré.</summary>
public sealed record RefreshSessionRequest(string RefreshToken);

/// <summary>Envoyé par l'app pour se déconnecter de l'appareil.</summary>
public sealed record SignOutRequest(string RefreshToken);

/// <summary>
/// Les jetons remis par l'API. Le jeton d'accès accompagne chaque requête (en-tête « Authorization: Bearer … ») ;
/// le jeton de rafraîchissement, gardé en lieu sûr sur l'appareil, sert à en obtenir un nouveau.
/// </summary>
public sealed record AuthTokensResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
