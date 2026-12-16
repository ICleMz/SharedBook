using SharedBook.Domain.Books;
using SharedBook.Domain.Common;

namespace SharedBook.Domain.Tests.Books;

// [Fact] : un test, un cas.
// [Theory] + [InlineData] : le même test, rejoué avec plusieurs jeux de données.
public sealed class IsbnTests
{
    [Theory]
    [InlineData("9780306406157", "9780306406157")]     // ISBN-13 brut
    [InlineData("978-0-306-40615-7", "9780306406157")] // avec des tirets
    [InlineData("978 0 306 40615 7", "9780306406157")] // avec des espaces
    [InlineData("0-306-40615-2", "9780306406157")]     // ISBN-10, converti en ISBN-13
    [InlineData("0-8044-2957-X", "9780804429573")]     // ISBN-10 dont la clé vaut 10 (X)
    [InlineData("080442957x", "9780804429573")]        // le x minuscule est accepté
    public void Parse_ValidIsbn_ReturnsNormalizedIsbn13(string input, string expected)
    {
        // Arrange : rien à préparer, l'entrée vient de InlineData.

        // Act : on exécute ce qu'on veut tester.
        var isbn = Isbn.Parse(input);

        // Assert : on vérifie le résultat.
        Assert.Equal(expected, isbn.Value);
    }

    [Theory]
    [InlineData("9780306406158")] // mauvaise clé de contrôle
    [InlineData("0-306-40615-3")] // mauvaise clé de contrôle (ISBN-10)
    [InlineData("978030640615")]  // trop court
    [InlineData("97803064061577")] // trop long
    [InlineData("97803064O6157")] // une lettre O à la place d'un zéro
    [InlineData("X306406152")]    // le X n'est permis qu'en dernière position
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void TryParse_InvalidIsbn_ReturnsFalse(string? input)
    {
        var success = Isbn.TryParse(input, out var isbn);

        Assert.False(success);
        Assert.Null(isbn);
    }

    [Fact]
    public void Parse_InvalidIsbn_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Isbn.Parse("123"));
    }

    [Fact]
    public void SameIsbnWrittenDifferently_AreEqual()
    {
        // Un objet valeur se compare par sa valeur : peu importe comment il a été saisi.
        Assert.Equal(Isbn.Parse("0-306-40615-2"), Isbn.Parse("978-0-306-40615-7"));
    }
}
