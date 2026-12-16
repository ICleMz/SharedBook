using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace SharedBook.Application.Accounts;

/// <summary>
/// Les jetons de rafraîchissement : 32 octets tirés au hasard par un générateur cryptographique.
/// En base, on ne garde que leur empreinte SHA-256.
/// </summary>
public static class RefreshTokens
{
    /// <summary>La longueur d'une empreinte : 32 octets écrits en hexadécimal.</summary>
    public const int HashLength = 64;

    public static (string Token, string Hash) Generate()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (token, Hash(token));
    }

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
