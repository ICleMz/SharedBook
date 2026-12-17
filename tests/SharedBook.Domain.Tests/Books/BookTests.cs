using SharedBook.Domain.Books;
using SharedBook.Domain.Common;

namespace SharedBook.Domain.Tests.Books;

public sealed class BookTests
{
    [Fact]
    public void Create_CleansTitleAuthorsAndSummary()
    {
        var book = Book.Create(
            title: "  L'Étranger ",
            authors: ["Albert Camus", " Albert Camus ", "  "],
            summary: "   ");

        string[] expectedAuthors = ["Albert Camus"];
        Assert.Equal("L'Étranger", book.Title);
        Assert.Equal(expectedAuthors, book.Authors);
        Assert.Null(book.Summary);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithoutTitle_Throws(string title)
    {
        Assert.Throws<DomainException>(() => Book.Create(title, ["Albert Camus"]));
    }

    [Fact]
    public void Create_TitleTooLong_Throws()
    {
        var title = new string('a', Book.TitleMaxLength + 1);

        Assert.Throws<DomainException>(() => Book.Create(title, ["Albert Camus"]));
    }

    [Fact]
    public void Create_WithAnIsbn_StartsWithThatEdition()
    {
        var folio = Isbn.Parse("9782070360024");

        var book = Book.Create("L'Étranger", ["Albert Camus"], folio, workKey: WorkKey.Parse("OL1230613W"));

        Assert.Equal([new Edition(folio)], book.Editions);
        Assert.Equal(WorkKey.Parse("OL1230613W"), book.WorkKey);
    }

    [Fact]
    public void AddEdition_GathersTheEditionsOfTheWork_EachOnlyOnce()
    {
        var folio = Isbn.Parse("9782070360024");
        var schoolEdition = Isbn.Parse("9782070306022");
        var book = Book.Create("L'Étranger", ["Albert Camus"], folio);

        book.AddEdition(schoolEdition);
        book.AddEdition(folio);

        Assert.Equal(2, book.Editions.Count);
        Assert.True(book.HasEdition(schoolEdition));
    }

    [Theory]
    [InlineData("OL1230613W", "OL1230613W")]
    [InlineData(" ol93842w ", "OL93842W")]
    public void WorkKey_IsAnIdentifier_WrittenInCapitals(string input, string expected) =>
        Assert.Equal(expected, WorkKey.Parse(input).Value);

    [Theory]
    [InlineData("")]
    [InlineData("/works/OL1W")]
    [InlineData("OL123456789012345678901W")]
    public void WorkKey_RejectsAnythingElse(string input) =>
        Assert.False(WorkKey.TryParse(input, out _));
}
