using System.Diagnostics.CodeAnalysis;
using SharedBook.Domain.Common;

namespace SharedBook.Domain.Books;

/// <summary>
/// Un ISBN valide, toujours stocké au format ISBN-13 sans tirets.
/// C'est un « objet valeur » : il n'a pas d'identité propre, deux ISBN de même valeur sont égaux,
/// et il est impossible d'en créer un invalide.
/// </summary>
/// <remarks>
/// Les ISBN-10 (anciens livres) sont convertis en ISBN-13 : le même livre trouvé sur Google Books
/// et sur Open Library aura ainsi toujours le même ISBN chez nous.
/// </remarks>
public sealed record Isbn
{
    private Isbn(string value) => Value = value;

    /// <summary>L'ISBN-13, sans tirets ni espaces.</summary>
    public string Value { get; }

    public static Isbn Parse(string input) =>
        TryParse(input, out var isbn)
            ? isbn
            : throw new DomainException($"« {input} » n'est pas un ISBN valide.");

    public static bool TryParse(string? input, [NotNullWhen(true)] out Isbn? isbn)
    {
        isbn = null;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var compact = string.Concat(input.Where(c => c is not ('-' or ' '))).ToUpperInvariant();

        if (compact.Length == 13 && IsValidIsbn13(compact))
        {
            isbn = new Isbn(compact);
        }
        else if (compact.Length == 10 && IsValidIsbn10(compact))
        {
            isbn = new Isbn(ConvertToIsbn13(compact));
        }

        return isbn is not null;
    }

    public override string ToString() => Value;

    // ISBN-13 : les chiffres sont pondérés alternativement par 1 et 3, la somme doit être un multiple de 10.
    private static bool IsValidIsbn13(string digits) =>
        digits.All(char.IsAsciiDigit) && Isbn13WeightedSum(digits) % 10 == 0;

    // ISBN-10 : les chiffres sont pondérés de 10 à 1, la somme doit être un multiple de 11.
    // Le dernier caractère peut être « X », qui vaut 10.
    private static bool IsValidIsbn10(string characters)
    {
        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            int digit;
            if (char.IsAsciiDigit(characters[i]))
            {
                digit = characters[i] - '0';
            }
            else if (i == 9 && characters[i] == 'X')
            {
                digit = 10;
            }
            else
            {
                return false;
            }

            sum += digit * (10 - i);
        }

        return sum % 11 == 0;
    }

    // Un ISBN-10 devient un ISBN-13 en ajoutant le préfixe 978 et en recalculant la clé de contrôle.
    private static string ConvertToIsbn13(string isbn10)
    {
        var body = "978" + isbn10[..9];
        var checkDigit = (10 - (Isbn13WeightedSum(body) % 10)) % 10;
        return body + checkDigit;
    }

    private static int Isbn13WeightedSum(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            sum += (digits[i] - '0') * (i % 2 == 0 ? 1 : 3);
        }

        return sum;
    }
}
