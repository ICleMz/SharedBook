using SharedBook.Application.Common;
using SharedBook.Application.Friendships;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Common;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Friendships;

public sealed class SendFriendRequestHandlerTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly InMemoryFriendshipRepository _friendships = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly SendFriendRequestHandler _handler;

    private readonly User _lea;
    private readonly User _manon;

    public SendFriendRequestHandlerTests()
    {
        _handler = new SendFriendRequestHandler(_users, _friendships, _unitOfWork, new FixedTimeProvider(Now));
        _lea = _users.Add(User.Create("Léa"));
        _manon = _users.Add(User.Create("Manon"));
    }

    [Fact]
    public async Task Handle_WithAFriendCode_SendsARequest()
    {
        var sent = await SendAsync(from: _lea, code: _manon.FriendCode);

        Assert.Equal(_manon.Id, sent.UserId);
        Assert.Equal("Manon", sent.DisplayName);
        Assert.False(sent.AreNowFriends);

        var request = Assert.Single(_friendships.Items);
        Assert.Equal(_lea.Id, request.RequesterId);
        Assert.Equal(_manon.Id, request.AddresseeId);
        Assert.Equal(FriendshipStatus.Pending, request.Status);
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_WhenTheOtherAlreadyAsked_TheyBecomeFriends()
    {
        // Manon avait demandé Léa en ami ; Léa entre le code de Manon : c'est un oui, pas une seconde demande.
        _friendships.Items.Add(Friendship.Request(_manon.Id, _lea.Id, Now));

        var sent = await SendAsync(from: _lea, code: _manon.FriendCode);

        Assert.True(sent.AreNowFriends);
        Assert.Equal(FriendshipStatus.Accepted, Assert.Single(_friendships.Items).Status);
    }

    [Fact]
    public async Task Handle_UnknownCode_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => SendAsync(from: _lea, code: FriendCode.New()));

        Assert.Empty(_friendships.Items);
    }

    [Fact]
    public async Task Handle_OwnCode_Throws() =>
        await Assert.ThrowsAsync<DomainException>(() => SendAsync(from: _lea, code: _lea.FriendCode));

    [Fact]
    public async Task Handle_RequestAlreadySent_ThrowsConflict()
    {
        await SendAsync(from: _lea, code: _manon.FriendCode);

        await Assert.ThrowsAsync<ConflictException>(() => SendAsync(from: _lea, code: _manon.FriendCode));
        Assert.Single(_friendships.Items);
    }

    [Fact]
    public async Task Handle_AlreadyFriends_ThrowsConflict()
    {
        _friendships.AddFriends(_lea.Id, _manon.Id);

        await Assert.ThrowsAsync<ConflictException>(() => SendAsync(from: _manon, code: _lea.FriendCode));
    }

    private Task<SentFriendRequest> SendAsync(User from, FriendCode code) =>
        _handler.HandleAsync(new SendFriendRequestCommand(from.Id, code), Cancellation);
}
