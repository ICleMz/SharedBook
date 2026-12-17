using SharedBook.Application.Accounts;
using SharedBook.Application.Common;
using SharedBook.Domain.Accounts;

namespace SharedBook.Infrastructure.Authentication;

/// <summary>
/// La connexion de développement : le « jeton » est simplement le nom de la personne.
/// Elle permet de tester l'app sur son PC sans compte Google. N'est enregistrée qu'en environnement de développement.
/// </summary>
internal sealed class DevelopmentIdTokenValidator : IIdTokenValidator
{
    public LoginProvider Provider => LoginProvider.Development;

    public Task<ExternalIdentity> ValidateAsync(string idToken, CancellationToken cancellationToken)
    {
        var displayName = idToken.Trim();
        if (displayName.Length == 0)
        {
            throw new AuthenticationFailedException("Il faut un nom pour se connecter en développement.");
        }

        // Le même nom mène toujours au même compte, quelle que soit la casse : « Léa » et « léa » sont une seule personne.
        return Task.FromResult(new ExternalIdentity(LoginProvider.Development, SubjectFor(displayName), displayName));
    }

    public static string SubjectFor(string displayName) => displayName.Trim().ToLowerInvariant();
}
