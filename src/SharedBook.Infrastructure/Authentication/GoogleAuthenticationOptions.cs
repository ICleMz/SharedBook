namespace SharedBook.Infrastructure.Authentication;

/// <summary>Le réglage de la connexion Google, lu dans la section « Authentication:Google ».</summary>
public sealed class GoogleAuthenticationOptions
{
    public const string SectionName = "Authentication:Google";

    /// <summary>Le document où Google publie ses clés de signature (norme OpenID Connect).</summary>
    public const string MetadataAddress = "https://accounts.google.com/.well-known/openid-configuration";

    /// <summary>Les deux formes sous lesquelles Google signe ses jetons.</summary>
    public static readonly IReadOnlyList<string> Issuers = ["https://accounts.google.com", "accounts.google.com"];

    /// <summary>
    /// Les identifiants clients OAuth de SharedBook, créés dans la console Google Cloud.
    /// Un jeton n'est accepté que s'il a été émis pour l'un d'eux : un jeton Google destiné à une autre app est refusé.
    /// </summary>
    public IReadOnlyList<string> ClientIds { get; set; } = [];
}
