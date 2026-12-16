using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using SharedBook.Domain.Users;

namespace SharedBook.Api.Authentication;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>L'identifiant de l'utilisateur connecté, lu dans son jeton d'accès (« sub »).</summary>
    public static UserId GetUserId(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(JwtRegisteredClaimNames.Sub), out var id)
            ? new UserId(id)
            : throw new InvalidOperationException("Le jeton d'accès ne contient pas d'identifiant d'utilisateur.");
}
