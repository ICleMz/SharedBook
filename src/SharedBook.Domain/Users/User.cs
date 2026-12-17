using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;

namespace SharedBook.Domain.Users;

/// <summary>
/// Un utilisateur de SharedBook. Son identité de connexion (Google aujourd'hui, Apple demain)
/// est gérée à part, par <see cref="Accounts.ExternalLogin"/> : l'utilisateur ne sait pas comment il s'est connecté.
/// </summary>
public sealed class User
{
    public const int DisplayNameMaxLength = 50;

    private User(UserId id, string displayName, ReactionVisibility defaultVisibility, FriendCode friendCode)
    {
        Id = id;
        DisplayName = displayName;
        DefaultVisibility = defaultVisibility;
        FriendCode = friendCode;
    }

    public UserId Id { get; }

    /// <summary>Le code à partager pour que des amis l'ajoutent.</summary>
    public FriendCode FriendCode { get; }

    /// <summary>Le nom affiché à ses amis.</summary>
    public string DisplayName { get; private set; }

    /// <summary>La visibilité proposée par défaut pour ses nouvelles réactions.</summary>
    public ReactionVisibility DefaultVisibility { get; private set; }

    /// <summary>Le mode de lecture de ses nouveaux livres. Par défaut : les repères.</summary>
    public ReadingMode DefaultReadingMode { get; private set; } = ReadingMode.Landmarks;

    /// <summary>Crée un utilisateur, avec son code ami. Par défaut, ses réactions sont visibles par ses amis.</summary>
    public static User Create(string displayName) =>
        new(UserId.New(), ValidateDisplayName(displayName), ReactionVisibility.Friends, FriendCode.New());

    public void Rename(string displayName) => DisplayName = ValidateDisplayName(displayName);

    public void ChangeDefaultVisibility(ReactionVisibility visibility)
    {
        if (!Enum.IsDefined(visibility))
        {
            throw new ArgumentOutOfRangeException(nameof(visibility), visibility, "Visibilité inconnue.");
        }

        DefaultVisibility = visibility;
    }

    public void ChangeDefaultReadingMode(ReadingMode mode)
    {
        if (!Enum.IsDefined(mode))
        {
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Mode de lecture inconnu.");
        }

        DefaultReadingMode = mode;
    }

    private static string ValidateDisplayName(string displayName)
    {
        var trimmed = displayName?.Trim();

        if (string.IsNullOrEmpty(trimmed))
        {
            throw new DomainException("Le nom affiché ne peut pas être vide.");
        }

        if (trimmed.Length > DisplayNameMaxLength)
        {
            throw new DomainException($"Le nom affiché ne peut pas dépasser {DisplayNameMaxLength} caractères.");
        }

        return trimmed;
    }
}
