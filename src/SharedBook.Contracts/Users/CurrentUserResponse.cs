namespace SharedBook.Contracts.Users;

/// <summary>Le profil de l'utilisateur connecté.</summary>
public sealed record CurrentUserResponse(Guid Id, string DisplayName);
