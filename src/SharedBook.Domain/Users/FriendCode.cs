using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using SharedBook.Domain.Common;

namespace SharedBook.Domain.Users;

/// <summary>
/// Le code ami d'un utilisateur (« K7QM-4XPA »), qu'il partage pour qu'on l'ajoute.
/// Personne ne peut trouver un utilisateur sans son code : SharedBook reste un cercle d'amis, pas un réseau social.
/// </summary>
public sealed record FriendCode
{
    /// <summary>
    /// Ni 0 ni O, ni 1, I ou L : impossible de les confondre en recopiant le code.
    /// 31 caractères sur 8 positions, soit plus de 800 milliards de codes possibles.
    /// </summary>
    public const string Alphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    private const int CharacterCount = 8;

    /// <summary>La longueur affichée et stockée : 8 caractères et un tiret au milieu.</summary>
    public const int Length = CharacterCount + 1;

    private FriendCode(string value) => Value = value;

    /// <summary>Le code, au format « XXXX-XXXX ».</summary>
    public string Value { get; }

    /// <summary>Tire un code au hasard, avec un générateur cryptographique : on ne peut pas le deviner.</summary>
    public static FriendCode New()
    {
        var characters = RandomNumberGenerator.GetItems<char>(Alphabet, CharacterCount);
        return new FriendCode(Format(new string(characters)));
    }

    public static FriendCode Parse(string input) =>
        TryParse(input, out var code)
            ? code
            : throw new DomainException($"« {input} » n'est pas un code ami valide.");

    /// <summary>Accepte le code tel qu'on le tape : minuscules, espaces ou sans tiret.</summary>
    public static bool TryParse(string? input, [NotNullWhen(true)] out FriendCode? code)
    {
        code = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var compact = string.Concat(input.Where(c => c is not ('-' or ' '))).ToUpperInvariant();
        if (compact.Length != CharacterCount || !compact.All(Alphabet.Contains))
        {
            return false;
        }

        code = new FriendCode(Format(compact));
        return true;
    }

    public override string ToString() => Value;

    private static string Format(string compact) => $"{compact[..4]}-{compact[4..]}";
}
