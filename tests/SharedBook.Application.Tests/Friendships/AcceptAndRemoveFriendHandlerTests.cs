using SharedBook.Application.Common;
using SharedBook.Application.Friendships;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Common;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Friendships;

public sealed class AcceptAndRemoveFriendHandlerTests
{
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private readonly UserId _lea = UserId.New();
    private readonly UserId _manon = UserId.New();

    [Fact]
    public async Task Accept_ByTheAddressee_MakesThemFriends()
    {
        var request = Friendship.Request(_manon, _lea, Now);
        _friendships.Items.Add(request);

        await AcceptAsync(userId: _lea, requesterId: _manon);

        Assert.Equal(FriendshipStatus.Accepted, request.Status);
        Assert.Equal(Now, request.AcceptedAt);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Accept_NoPendingRequest_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(() => AcceptAsync(userId: _lea, requesterId: _manon));

    [Fact]
    public async Task Accept_OwnRequest_Throws()
    {
        // Léa a envoyé la demande : ce n'est pas à elle de l'accepter.
        _friendships.Items.Add(Friendship.Request(_lea, _manon, Now));

        await Assert.ThrowsAsync<DomainException>(() => AcceptAsync(userId: _lea, requesterId: _manon));
        Assert.Equal(0, _unitOfWork.SaveCount);
    }

    [Theory]
    [InlineData(true)] // retirer une amie
    [InlineData(false)] // refuser une demande reçue
    public async Task Remove_DeletesTheLink_WhicheverSideAsks(bool accepted)
    {
        var friendship = Friendship.Request(_manon, _lea, Now);
        if (accepted)
        {
            friendship.Accept(_lea, Now);
        }

        _friendships.Items.Add(friendship);

        await new RemoveFriendHandler(_friendships, _unitOfWork)
            .HandleAsync(new RemoveFriendCommand(_lea, _manon), Cancellation);

        Assert.Empty(_friendships.Items);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Remove_NoLink_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(
            () => new RemoveFriendHandler(_friendships, _unitOfWork).HandleAsync(new RemoveFriendCommand(_lea, _manon), Cancellation));

    private Task AcceptAsync(UserId userId, UserId requesterId) =>
        new AcceptFriendRequestHandler(_friendships, _unitOfWork, new FixedTimeProvider(Now))
            .HandleAsync(new AcceptFriendRequestCommand(userId, requesterId), Cancellation);
}
