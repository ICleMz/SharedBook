using Microsoft.Extensions.Logging.Abstractions;
using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Domain.Books;
using SharedBook.Infrastructure.Catalog;

namespace SharedBook.Api.IntegrationTests.Catalog;

public sealed class FallbackBookCatalogTests
{
    private static readonly CatalogBook Stranger =
        new(Isbn.Parse("9782070360024"), "L'Étranger", ["Albert Camus"], Summary: null, CoverUrl: null);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FirstSourceFinds_TheNextIsNotAsked()
    {
        var google = StubSource.Finding(Stranger);
        var openLibrary = StubSource.Finding(Stranger);

        var books = await Catalog(google, openLibrary).SearchAsync("camus", Cancellation);

        Assert.Single(books);
        Assert.Equal(0, openLibrary.CallCount);
    }

    [Fact]
    public async Task FirstSourceFails_TheNextTakesOver()
    {
        var books = await Catalog(StubSource.Failing(), StubSource.Finding(Stranger)).SearchAsync("camus", Cancellation);

        Assert.Single(books);
    }

    [Fact]
    public async Task FirstSourceFindsNothing_TheNextIsAsked()
    {
        var book = await Catalog(StubSource.Finding(), StubSource.Finding(Stranger)).FindByIsbnAsync(Stranger.Isbn, Cancellation);

        Assert.Equal(Stranger, book);
    }

    [Fact]
    public async Task EditionWithoutItsWork_TheNextSourceCompletesIt()
    {
        // Google Books décrit l'édition, mais ne connaît pas les œuvres : Open Library la complète.
        var openLibrary = StubSource.Finding(Stranger with { Title = "L’étranger", WorkKey = WorkKey.Parse("OL1230613W") });

        var book = await Catalog(StubSource.Finding(Stranger), openLibrary).FindByIsbnAsync(Stranger.Isbn, Cancellation);

        Assert.Equal("L'Étranger", book?.Title);                     // les informations du premier
        Assert.Equal(WorkKey.Parse("OL1230613W"), book?.WorkKey);    // l'œuvre du second
    }

    [Fact]
    public async Task EditionWithItsWork_TheNextSourceIsNotAsked()
    {
        var openLibrary = StubSource.Finding(Stranger);

        await Catalog(StubSource.Finding(Stranger with { WorkKey = WorkKey.Parse("OL1230613W") }), openLibrary)
            .FindByIsbnAsync(Stranger.Isbn, Cancellation);

        Assert.Equal(0, openLibrary.CallCount);
    }

    [Fact]
    public async Task NobodyKnowsTheWork_TheEditionIsStillFound()
    {
        var book = await Catalog(StubSource.Finding(Stranger), StubSource.Failing()).FindByIsbnAsync(Stranger.Isbn, Cancellation);

        Assert.Equal(Stranger, book);
    }

    [Fact]
    public async Task DisabledSource_IsNotAsked()
    {
        var google = StubSource.Finding(Stranger, isEnabled: false);

        await Catalog(google, StubSource.Finding(Stranger)).SearchAsync("camus", Cancellation);

        Assert.Equal(0, google.CallCount);
    }

    [Fact]
    public async Task NothingFoundAnywhere_IsNotAnError() =>
        Assert.Empty(await Catalog(StubSource.Finding(), StubSource.Failing()).SearchAsync("zzzz", Cancellation));

    [Fact]
    public async Task EverySourceFails_ThrowsCatalogUnavailable() =>
        await Assert.ThrowsAsync<CatalogUnavailableException>(
            () => Catalog(StubSource.Failing(), StubSource.Failing()).SearchAsync("camus", Cancellation));

    [Fact]
    public async Task CancellationByTheCaller_IsNotTreatedAsAFailure()
    {
        // L'app a abandonné la requête : inutile d'essayer le catalogue suivant.
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        var openLibrary = StubSource.Finding(Stranger);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Catalog(StubSource.Cancelled(), openLibrary).SearchAsync("camus", cancelled.Token));
        Assert.Equal(0, openLibrary.CallCount);
    }

    private static FallbackBookCatalog Catalog(params IBookCatalogSource[] sources) =>
        new(sources, NullLogger<FallbackBookCatalog>.Instance);

    private sealed class StubSource(Func<IReadOnlyList<CatalogBook>> answer, bool isEnabled = true) : IBookCatalogSource
    {
        public int CallCount { get; private set; }

        public string Name => "Catalogue de test";

        public bool IsEnabled => isEnabled;

        public static StubSource Finding(params CatalogBook[] books) => new(() => books);

        public static StubSource Finding(CatalogBook book, bool isEnabled) => new(() => [book], isEnabled);

        public static StubSource Failing() => new(() => throw new HttpRequestException("Service indisponible"));

        public static StubSource Cancelled() => new(() => throw new OperationCanceledException());

        public Task<IReadOnlyList<CatalogBook>> SearchAsync(string text, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(answer());
        }

        public Task<CatalogBook?> FindByIsbnAsync(Isbn isbn, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(answer().FirstOrDefault(book => book.Isbn == isbn));
        }
    }
}
