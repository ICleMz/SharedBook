using System.Diagnostics.CodeAnalysis;
using SharedBook.Domain.Common;

namespace SharedBook.Domain.Books;

/// <summary>
/// L'identifiant d'une œuvre dans les catalogues publics (« OL93842W » chez Open Library, pour <i>Bel-Ami</i>).
/// C'est lui qui dit que deux éditions sont le même livre : leurs lecteurs partagent alors les mêmes réactions.
/// </summary>
public sealed record WorkKey
{
    public const int MaxLength = 20;

    private WorkKey(string value) => Value = value;

    public string Value { get; }

    public static WorkKey Parse(string input) =>
        TryParse(input, out var key)
            ? key
            : throw new DomainException($"« {input} » n'est pas un identifiant d'œuvre valide.");

    /// <summary>Lettres et chiffres seulement : c'est un identifiant, pas un texte.</summary>
    public static bool TryParse(string? input, [NotNullWhen(true)] out WorkKey? key)
    {
        key = null;
        var trimmed = input?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaxLength || !trimmed.All(char.IsAsciiLetterOrDigit))
        {
            return false;
        }

        key = new WorkKey(trimmed.ToUpperInvariant());
        return true;
    }

    public override string ToString() => Value;
}
