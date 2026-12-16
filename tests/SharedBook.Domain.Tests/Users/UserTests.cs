using SharedBook.Domain.Common;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Tests.Users;

public sealed class UserTests
{
    [Fact]
    public void Create_TrimsNameAndSharesWithFriendsByDefault()
    {
        var user = User.Create("  Léa ");

        Assert.Equal("Léa", user.DisplayName);
        Assert.Equal(ReactionVisibility.Friends, user.DefaultVisibility);
    }

    [Fact]
    public void Create_GivesEachUserTheirOwnFriendCode() =>
        Assert.NotEqual(User.Create("Léa").FriendCode, User.Create("Léa").FriendCode);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_Throws(string displayName)
    {
        Assert.Throws<DomainException>(() => User.Create(displayName));
    }

    [Fact]
    public void Create_NameTooLong_Throws()
    {
        Assert.Throws<DomainException>(() => User.Create(new string('a', User.DisplayNameMaxLength + 1)));
    }

    [Fact]
    public void ChangeDefaultVisibility_UpdatesIt()
    {
        var user = User.Create("Léa");

        user.ChangeDefaultVisibility(ReactionVisibility.Private);

        Assert.Equal(ReactionVisibility.Private, user.DefaultVisibility);
    }
}
