namespace SharedBook.Infrastructure.Authentication;

/// <summary>Le réglage de « Se connecter avec Apple », lu dans la section « Authentication:Apple ».</summary>
public sealed class AppleAuthenticationOptions
{
    public const string SectionName = "Authentication:Apple";

    /// <summary>Le document où Apple publie ses clés de signature (norme OpenID Connect).</summary>
    public const string MetadataAddress = "https://appleid.apple.com/.well-known/openid-configuration";

    public static readonly IReadOnlyList<string> Issuers = ["https://appleid.apple.com"];

    /// <summary>
    /// Les identifiants pour lesquels Apple émet les jetons de SharedBook : l'identifiant de l'app iPhone
    /// (son « bundle ID », par exemple « com.sharedbook.app »). Un jeton émis pour une autre app est refusé.
    /// </summary>
    public IReadOnlyList<string> ClientIds { get; set; } = [];
}
