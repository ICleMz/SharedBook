using SharedBook.Contracts.Books;
using SharedBook.Contracts.Readings;
using SharedBook.Mobile.Core.Navigation;
using SharedBook.Mobile.Core.ViewModels;
using static SharedBook.Mobile.Core.Tests.TestData;

namespace SharedBook.Mobile.Core.Tests;

/// <summary>Les notes dans l'app : les donner, les montrer, et ajouter un livre déjà lu.</summary>
public sealed class RatingsTests
{
    private readonly FakeApiClient _api = new();
    private readonly FakeNavigator _navigator = new();

    [Theory]
    [InlineData(0, null, null)]
    [InlineData(1, null, "1 note, pas encore de moyenne")]
    [InlineData(2, null, "2 notes, pas encore de moyenne")]
    [InlineData(37, 4.25, "4,3 ★ · 37 notes")]
    [InlineData(3, 4.0, "4,0 ★ · 3 notes")]
    public void Average_IsWrittenInFrench(int count, double? average, string? expected) =>
        Assert.Equal(expected, Ratings.DescribeAverage(count, average));

    [Fact]
    public void Stars_ShowTheRatingOutOfFive() => Assert.Equal("★★★★☆", Ratings.Stars(4));

    [Fact]
    public async Task FinishedBook_ShowsMyRating_AndLetsMeChangeIt()
    {
        _api.Reading = _api.Reading with { FinishedAt = Now, Rating = 3 };
        _api.BookRatings = new BookRatingsResponse(3, 4.0, 3, [new FriendRatingResponse("Manon", 5)]);
        using var voices = new TestVoices(_api, TimeProvider.System);
        var viewModel = new BookViewModel(_api, _navigator, new FakeDialogService(), voices.Player, voices.Outbox, new ManualTimeProvider(Now));

        await viewModel.LoadAsync();

        Assert.Equal([true, true, true, false, false], viewModel.StarOptions.Select(star => star.IsFilled));
        Assert.Equal("4,0 ★ · 3 notes", viewModel.AverageText);
        Assert.Equal(new FriendRatingItem("Manon", "★★★★★"), Assert.Single(viewModel.FriendRatings));

        await viewModel.RateCommand.ExecuteAsync(viewModel.StarOptions[4]);

        Assert.Equal([5], _api.GivenRatings);
        Assert.All(viewModel.StarOptions, star => Assert.True(star.IsFilled));
        Assert.Equal("Ta note", viewModel.RatingPrompt);
    }

    [Fact]
    public async Task AlreadyRead_AddsTheBookFinished_ThenOpensIt()
    {
        var viewModel = new AddBookViewModel(_api, _navigator);
        var result = CatalogResult.From(new CatalogBookResponse("9782070360024", "L'Étranger", ["Albert Camus"], null, null, BookId: null));

        await viewModel.ChooseAlreadyReadCommand.ExecuteAsync(result);

        Assert.Equal(["9782070360024"], _api.AddedIsbns);
        Assert.True(Assert.Single(_api.StartedReadings).AlreadyRead);
        Assert.Equal(Routes.Book, Assert.Single(_navigator.Visited));
    }

    [Fact]
    public void SearchResult_InSharedBook_ShowsItsAverage()
    {
        var result = CatalogResult.From(new CatalogBookResponse(
            "9782070360024", "L'Étranger", ["Albert Camus"], null, null, Guid.NewGuid(), RatingCount: 12, AverageRating: 4.1));

        Assert.Equal("4,1 ★ · 12 notes", result.RatingText);
    }
}
