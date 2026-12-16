using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace SharedBook.Infrastructure.Authentication;

/// <summary>
/// Le réglage des jetons d'accès de l'API, lu dans la section « Authentication:AccessTokens ».
/// L'API s'en sert pour émettre les jetons, et pour les vérifier à chaque requête.
/// </summary>
public sealed class AccessTokenOptions
{
    public const string SectionName = "Authentication:AccessTokens";

    /// <summary>La taille minimale de la clé, imposée par l'algorithme HMAC-SHA256 : 256 bits.</summary>
    public const int MinimumSigningKeyBytes = 32;

    public string Issuer { get; set; } = "sharedbook-api";

    public string Audience { get; set; } = "sharedbook-app";

    /// <summary>
    /// La clé secrète qui signe les jetons. Elle n'est jamais dans le dépôt : en local, Aspire la génère
    /// et la garde dans les secrets utilisateur ; en production, elle viendra d'un coffre-fort (Azure Key Vault).
    /// </summary>
    public string SigningKey { get; set; } = string.Empty;

    /// <summary>Courte durée : un jeton volé ne sert pas longtemps, et l'app le renouvelle en silence.</summary>
    public TimeSpan Lifetime { get; set; } = TimeSpan.FromMinutes(15);

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));

    /// <summary>Les règles qu'un jeton doit respecter pour être accepté par l'API.</summary>
    public TokenValidationParameters CreateValidationParameters() => new()
    {
        ValidIssuer = Issuer,
        ValidAudience = Audience,
        IssuerSigningKey = CreateSigningKey(),
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        // Tolérance pour les horloges légèrement décalées (5 minutes par défaut, c'est beaucoup pour un jeton de 15).
        ClockSkew = TimeSpan.FromSeconds(30),
    };
}
