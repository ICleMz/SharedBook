using SharedBook.Domain.Accounts;
using SharedBook.Domain.Common;
using SharedBook.Domain.Users;
using static SharedBook.Domain.Tests.TestData;

namespace SharedBook.Domain.Tests.Accounts;

public sealed class ExternalLoginTests
{
    [Fact]
    public void Link_TiesTheProviderIdentityToTheUser()
    {
        var userId = UserId.New();

        var login = ExternalLogin.Link(userId, LoginProvider.Google, "109876543210", Now);

        Assert.Equal(userId, login.UserId);
        Assert.Equal(LoginProvider.Google, login.Provider);
        Assert.Equal("109876543210", login.Subject);
        Assert.Equal(Now, login.LinkedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Link_EmptySubject_Throws(string subject) =>
        Assert.Throws<DomainException>(() => ExternalLogin.Link(UserId.New(), LoginProvider.Google, subject, Now));

    [Fact]
    public void Link_TooLongSubject_Throws()
    {
        var subject = new string('1', ExternalLogin.SubjectMaxLength + 1);

        Assert.Throws<DomainException>(() => ExternalLogin.Link(UserId.New(), LoginProvider.Google, subject, Now));
    }
}
