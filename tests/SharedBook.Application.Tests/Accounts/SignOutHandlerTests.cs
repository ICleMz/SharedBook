using SharedBook.Application.Accounts;
using SharedBook.Application.Tests.Fakes;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Users;
using static SharedBook.Application.Tests.TestData;

namespace SharedBook.Application.Tests.Accounts;

public sealed class SignOutHandlerTests
{
    private readonly InMemorySessionRepository _sessions = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly SignOutHandler _handler;

    public SignOutHandlerTests() => _handler = new SignOutHandler(_sessions, _unitOfWork, new FixedTimeProvider(Now));

    [Fact]
    public async Task Handle_ClosesTheSession()
    {
        var (token, hash) = RefreshTokens.Generate();
        var session = Session.Open(UserId.New(), hash, Now);
        _sessions.Add(session);

        await _handler.HandleAsync(new SignOutCommand(token), Cancellation);

        Assert.False(session.IsActive(Now));
        Assert.Equal(1, _unitOfWork.SaveCount);
    }

    [Fact]
    public async Task Handle_UnknownToken_DoesNothing()
    {
        await _handler.HandleAsync(new SignOutCommand("unknown-token"), Cancellation);

        Assert.Equal(0, _unitOfWork.SaveCount);
    }
}
