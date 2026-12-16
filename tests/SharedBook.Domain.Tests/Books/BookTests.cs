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
}
