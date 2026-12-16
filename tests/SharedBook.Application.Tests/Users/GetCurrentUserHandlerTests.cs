using SharedBook.Application.Common;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Application.Users;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Users;

public sealed class GetCurrentUserHandlerTests
{
    private readonly InMemoryUserRepository _users = new();
    private readonly GetCurrentUserHandler _handler;

    public GetCurrentUserHandlerTests() => _handler = new GetCurrentUserHandler(_users);

    [Fact]
    public async Task Handle_ReturnsTheProfile()
    {
        var user = _users.Add(User.Create("Léa"));

        var profile = await _handler.HandleAsync(new GetCurrentUserQuery(user.Id), Cancellation);

        Assert.Equal(user.Id, profile.Id);
        Assert.Equal("Léa", profile.DisplayName);
        Assert.Equal(ReactionVisibility.Friends, profile.DefaultVisibility);
    }

    [Fact]
    public async Task Handle_UnknownUser_ThrowsNotFound() =>
        await Assert.ThrowsAsync<NotFoundException>(
            () => _handler.HandleAsync(new GetCurrentUserQuery(UserId.New()), Cancellation));
}
