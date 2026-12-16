namespace SharedBook.Domain.Friendships;

/// <summary>Identifiant d'une amitié.</summary>
public readonly record struct FriendshipId(Guid Value)
{
    public static FriendshipId New() => new(Guid.CreateVersion7());
}
