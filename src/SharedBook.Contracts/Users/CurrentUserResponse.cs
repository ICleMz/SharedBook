using SharedBook.Contracts.Readings;

namespace SharedBook.Contracts.Users;

/// <summary>Le profil de l'utilisateur connecté.</summary>
/// <param name="FriendCode">Le code à partager pour que des amis l'ajoutent.</param>
/// <param name="DefaultReadingMode">Le mode de lecture de ses nouveaux livres.</param>
public sealed record CurrentUserResponse(Guid Id, string DisplayName, string FriendCode, ReadingMode DefaultReadingMode);
