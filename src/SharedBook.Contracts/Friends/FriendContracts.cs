namespace SharedBook.Contracts.Friends;

/// <summary>Demander quelqu'un en ami, avec le code ami qu'il a partagé (« K7QM-4XPA », tirets et majuscules facultatifs).</summary>
public sealed record SendFriendRequestRequest(string FriendCode);

/// <param name="AreNowFriends">
/// Vrai si cette personne avait déjà envoyé une demande : vous êtes amis tout de suite.
/// Sinon, la demande attend sa réponse.
/// </param>
public sealed record SentFriendRequestResponse(Guid UserId, string DisplayName, bool AreNowFriends);

/// <param name="Since">La date de l'amitié, ou celle de la demande si elle est en attente.</param>
public sealed record FriendResponse(Guid UserId, string DisplayName, DateTimeOffset Since);

/// <summary>Mes amis, les demandes que j'ai reçues, et celles que j'ai envoyées.</summary>
public sealed record FriendsResponse(
    IReadOnlyList<FriendResponse> Friends,
    IReadOnlyList<FriendResponse> IncomingRequests,
    IReadOnlyList<FriendResponse> OutgoingRequests);
