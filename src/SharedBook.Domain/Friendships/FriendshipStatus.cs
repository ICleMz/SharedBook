namespace SharedBook.Domain.Friendships;

public enum FriendshipStatus
{
    /// <summary>La demande est envoyée, en attente de réponse.</summary>
    Pending,

    /// <summary>La demande est acceptée : les deux utilisateurs sont amis.</summary>
    Accepted,
}
