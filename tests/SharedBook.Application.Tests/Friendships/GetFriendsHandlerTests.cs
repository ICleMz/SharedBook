using SharedBook.Application.Friendships;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Friendships;

public sealed class GetFriendsHandlerTests
{
    [Fact]
    public async Task Handle_SortsFriendsAndRequests()
    {
        var users = new InMemoryUserRepository();
        var friendships = new InMemoryFriendshipRepository();
        var lea = users.Add(User.Create("Léa"));
        var manon = users.Add(User.Create("Manon"));
        var chloe = users.Add(User.Create("Chloé"));
        var hugo = users.Add(User.Create("Hugo"));
        var ines = users.Add(User.Create("Inès"));

        friendships.AddFriends(lea.Id, manon.Id); // Léa a demandé, Manon a accepté
        friendships.AddFriends(chloe.Id, lea.Id); // Chloé a demandé, Léa a accepté
        friendships.Items.Add(Friendship.Request(hugo.Id, lea.Id, Now)); // Hugo attend la réponse de Léa
        friendships.Items.Add(Friendship.Request(lea.Id, ines.Id, Now)); // Léa attend la réponse d'Inès

        var overview = await new GetFriendsHandler(friendships, users)
            .HandleAsync(new GetFriendsQuery(lea.Id), Cancellation);

        string[] expectedFriends = ["Chloé", "Manon"];
        Assert.Equal(expectedFriends, overview.Friends.Select(friend => friend.DisplayName));
        Assert.Equal("Hugo", Assert.Single(overview.IncomingRequests).DisplayName);
        Assert.Equal("Inès", Assert.Single(overview.OutgoingRequests).DisplayName);
    }
}
