using SharedBook.Domain.Common;
using SharedBook.Domain.Users;

namespace SharedBook.Domain.Tests.Users;

public sealed class FriendCodeTests
{
    [Fact]
    public void New_HasTheExpectedFormat()
    {
        var code = FriendCode.New().Value;

        Assert.Equal(FriendCode.Length, code.Length);
        Assert.Equal('-', code[4]);
        Assert.All(code.Replace("-", string.Empty, StringComparison.Ordinal), c => Assert.Contains(c, FriendCode.Alphabet));
    }

    [Fact]
    public void New_GivesDifferentCodes()
    {
        var codes = Enumerable.Range(0, 1000).Select(_ => FriendCode.New()).ToHashSet();

        Assert.Equal(1000, codes.Count);
    }

    [Theory]
    [InlineData("K7QM-4XPA")]
    [InlineData("k7qm-4xpa")] // en minuscules
    [InlineData("K7QM4XPA")] // sans tiret
    [InlineData(" K7QM 4XPA ")] // avec des espaces
    public void Parse_AcceptsTheCodeAsTyped(string input) =>
        Assert.Equal("K7QM-4XPA", FriendCode.Parse(input).Value);

    [Theory]
    [InlineData("")]
    [InlineData("K7QM-4XP")] // trop court
    [InlineData("K7QM-4XPAB")] // trop long
    [InlineData("K7QM-4XP0")] // le chiffre 0 n'existe pas dans l'alphabet
    [InlineData("K7QM-4XPO")] // la lettre O non plus
    public void Parse_InvalidCode_Throws(string input) =>
        Assert.Throws<DomainException>(() => FriendCode.Parse(input));

    [Fact]
    public void TwoCodesWithTheSameValue_AreEqual() =>
        Assert.Equal(FriendCode.Parse("K7QM-4XPA"), FriendCode.Parse("k7qm4xpa"));
}
