using SharedBook.Domain.Common;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Friendships;

public sealed class FriendshipTests
{
    private readonly UserId _lea = UserId.New();
    private readonly UserId _manon = UserId.New();

    [Fact]
    public void Request_CreatesPendingFriendship()
    {
        var friendship = Friendship.Request(_lea, _manon, Now);

        Assert.Equal(FriendshipStatus.Pending, friendship.Status);
        Assert.Null(friendship.AcceptedAt);
    }

    [Fact]
    public void Request_ToYourself_Throws()
    {
        Assert.Throws<DomainException>(() => Friendship.Request(_lea, _lea, Now));
    }

    [Fact]
    public void Accept_ByAddressee_MakesThemFriends()
    {
        var friendship = Friendship.Request(_lea, _manon, Now);

        friendship.Accept(_manon, Now);

        Assert.Equal(FriendshipStatus.Accepted, friendship.Status);
        Assert.Equal(Now, friendship.AcceptedAt);
    }

    [Fact]
    public void Accept_ByRequester_Throws()
    {
        var friendship = Friendship.Request(_lea, _manon, Now);

        Assert.Throws<DomainException>(() => friendship.Accept(_lea, Now));
    }

    [Fact]
    public void Accept_Twice_Throws()
    {
        var friendship = Friendship.Request(_lea, _manon, Now);
        friendship.Accept(_manon, Now);

        Assert.Throws<DomainException>(() => friendship.Accept(_manon, Now));
    }

    [Fact]
    public void IsBetween_WorksInBothDirections()
    {
        var friendship = Friendship.Request(_lea, _manon, Now);

        Assert.True(friendship.IsBetween(_lea, _manon));
        Assert.True(friendship.IsBetween(_manon, _lea));
        Assert.False(friendship.IsBetween(_lea, UserId.New()));
    }
}
