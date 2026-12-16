using SharedBook.Domain.Accounts;
using SharedBook.Domain.Common;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Accounts;

public sealed class SessionTests
{
    [Fact]
    public void Open_IsActiveUntilItsLifetimeEnds()
    {
        var session = Session.Open(UserId.New(), "hash-1", Now);

        Assert.Equal(Now + Session.Lifetime, session.ExpiresAt);
        Assert.True(session.IsActive(Now));
        Assert.True(session.IsActive(session.ExpiresAt.AddSeconds(-1)));
        Assert.False(session.IsActive(session.ExpiresAt));
    }

    [Fact]
    public void Rotate_ReplacesTheTokenAndExtendsTheSession()
    {
        var session = Session.Open(UserId.New(), "hash-1", Now);
        var later = Now.AddDays(10);

        session.Rotate("hash-2", later);

        Assert.Equal("hash-2", session.RefreshTokenHash);
        Assert.Equal(later + Session.Lifetime, session.ExpiresAt);
        Assert.True(session.IsReplacedToken("hash-1"));
        Assert.False(session.IsReplacedToken("hash-2"));
    }

    [Fact]
    public void Rotate_RevokedSession_Throws()
    {
        var session = Session.Open(UserId.New(), "hash-1", Now);
        session.Revoke(Now);

        Assert.Throws<DomainException>(() => session.Rotate("hash-2", Now));
    }

    [Fact]
    public void Rotate_ExpiredSession_Throws()
    {
        var session = Session.Open(UserId.New(), "hash-1", Now);

        Assert.Throws<DomainException>(() => session.Rotate("hash-2", session.ExpiresAt));
    }

    [Fact]
    public void Revoke_ClosesTheSession_AndKeepsTheFirstDate()
    {
        var session = Session.Open(UserId.New(), "hash-1", Now);

        session.Revoke(Now.AddHours(1));
        session.Revoke(Now.AddHours(2));

        Assert.False(session.IsActive(Now.AddHours(3)));
        Assert.Equal(Now.AddHours(1), session.RevokedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Open_EmptyHash_Throws(string hash) =>
        Assert.Throws<DomainException>(() => Session.Open(UserId.New(), hash, Now));
}
