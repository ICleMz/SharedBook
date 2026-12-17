using Microsoft.EntityFrameworkCore;
using SharedBook.Domain.Books;
using SharedBook.Domain.Friendships;
using SharedBook.Domain.Reactions;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.Persistence;

/// <summary>
/// Vérifie que chaque entité du Domain fait l'aller-retour vers la base sans rien perdre,
/// et que les contraintes de la base protègent bien les données.
/// </summary>
/// <remarks>
/// Chaque test enregistre avec un DbContext et relit avec un autre : sinon, EF Core renverrait
/// l'objet gardé en mémoire, et on ne testerait pas vraiment la base.
/// </remarks>
[Collection(DatabaseCollection.Name)]
public sealed class PersistenceTests(SqlServerFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task User_RoundTrip()
    {
        var user = User.Create("Léa");
        user.ChangeDefaultVisibility(ReactionVisibility.Private);

        await SaveAsync(user);

        await using var dbContext = database.CreateDbContext();
        var reloaded = await dbContext.Users.SingleAsync(u => u.Id == user.Id, CancellationToken);
        Assert.Equal("Léa", reloaded.DisplayName);
        Assert.Equal(ReactionVisibility.Private, reloaded.DefaultVisibility);
        Assert.Equal(user.FriendCode, reloaded.FriendCode);
    }

    [Fact]
    public async Task Book_RoundTrip()
    {
        // La base est partagée entre les tests : l'œuvre doit être unique, on en tire une au hasard.
        var workKey = WorkKey.Parse($"OL{Random.Shared.Next(1_000_000, 9_999_999)}W");
        var book = Book.Create(
            "L'Étranger",
            ["Albert Camus"],
            Isbn.Parse("978-2-07-036002-4"),
            "Meursault, un employé de bureau à Alger…",
            new Uri("https://covers.example.com/etranger.jpg"),
            workKey);

        await SaveAsync(book);

        await using var dbContext = database.CreateDbContext();
        var reloaded = await dbContext.Books.SingleAsync(b => b.Id == book.Id, CancellationToken);
        string[] expectedAuthors = ["Albert Camus"];
        Assert.Equal("L'Étranger", reloaded.Title);
        Assert.Equal(expectedAuthors, reloaded.Authors);
        Assert.Equal(book.Editions, reloaded.Editions);
        Assert.Equal(workKey, reloaded.WorkKey);
        Assert.Equal(book.Summary, reloaded.Summary);
        Assert.Equal(book.CoverUrl, reloaded.CoverUrl);
    }

    [Fact]
    public async Task Book_NewEditionOfASavedBook_IsSaved()
    {
        var book = Book.Create("Bel-Ami", ["Guy de Maupassant"]);
        await SaveAsync(book);
        var pocketEdition = Isbn.Parse("9782253004219");

        await using (var dbContext = database.CreateDbContext())
        {
            var saved = await dbContext.Books.SingleAsync(b => b.Id == book.Id, CancellationToken);
            saved.AddEdition(pocketEdition);
            await dbContext.SaveChangesAsync(CancellationToken);
        }

        await using var check = database.CreateDbContext();
        var reloaded = await check.Books.SingleAsync(b => b.Id == book.Id, CancellationToken);
        Assert.Equal([new Edition(pocketEdition)], reloaded.Editions);
    }

    [Fact]
    public async Task Reading_RoundTrip()
    {
        var (user, book) = await CreateUserAndBookAsync();
        var reading = Reading.Start(user.Id, book.Id, Now);
        reading.FinishChapter(12);
        reading.FinishBook(Now.AddDays(3));

        await SaveAsync(reading);

        await using var dbContext = database.CreateDbContext();
        var reloaded = await dbContext.Readings.SingleAsync(r => r.Id == reading.Id, CancellationToken);
        Assert.Equal(user.Id, reloaded.UserId);
        Assert.Equal(book.Id, reloaded.BookId);
        Assert.Equal(12, reloaded.LastFinishedChapter);
        Assert.Equal(Now.AddDays(3), reloaded.FinishedAt);
        Assert.True(reloaded.IsFinished);
    }

    [Theory]
    [InlineData("emotion")]
    [InlineData("text")]
    [InlineData("voice")]
    public async Task Reaction_RoundTrip_ForEachContentType(string contentType)
    {
        ReactionContent content = contentType switch
        {
            "emotion" => new EmotionContent(Emotion.Shock),
            "text" => new TextContent("Je n'en reviens pas !"),
            _ => new VoiceContent(TimeSpan.FromSeconds(42)),
        };
        var (user, book) = await CreateUserAndBookAsync();
        var reading = Reading.Start(user.Id, book.Id, Now);
        var reaction = Reaction.Create(reading, chapter: 1, content, ReactionVisibility.Friends, Now);

        await SaveAsync(reading, reaction);

        await using var dbContext = database.CreateDbContext();
        var reloaded = await dbContext.Reactions.SingleAsync(r => r.Id == reaction.Id, CancellationToken);
        Assert.Equal(content, reloaded.Content);
        Assert.Equal(user.Id, reloaded.AuthorId);
        Assert.Equal(1, reloaded.Chapter);
        Assert.Equal(ReactionVisibility.Friends, reloaded.Visibility);
    }

    [Fact]
    public async Task Friendship_RoundTrip()
    {
        var lea = User.Create("Léa");
        var manon = User.Create("Manon");
        var friendship = Friendship.Request(lea.Id, manon.Id, Now);
        friendship.Accept(manon.Id, Now.AddHours(1));

        await SaveAsync(lea, manon, friendship);

        await using var dbContext = database.CreateDbContext();
        var reloaded = await dbContext.Friendships.SingleAsync(f => f.Id == friendship.Id, CancellationToken);
        Assert.Equal(FriendshipStatus.Accepted, reloaded.Status);
        Assert.Equal(Now.AddHours(1), reloaded.AcceptedAt);
        Assert.True(reloaded.IsBetween(lea.Id, manon.Id));
    }

    [Fact]
    public async Task TwoBooksWithTheSameIsbn_AreRejected()
    {
        await SaveAsync(Book.Create("Livre", [], Isbn.Parse("0-306-40615-2")));

        await Assert.ThrowsAsync<DbUpdateException>(
            () => SaveAsync(Book.Create("Le même livre", [], Isbn.Parse("978-0-306-40615-7"))));
    }

    [Fact]
    public async Task TwoReadingsOfTheSameBookByTheSameUser_AreRejected()
    {
        var (user, book) = await CreateUserAndBookAsync();
        await SaveAsync(Reading.Start(user.Id, book.Id, Now));

        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(Reading.Start(user.Id, book.Id, Now)));
    }

    [Fact]
    public async Task TheSameFriendRequestTwice_IsRejected()
    {
        var lea = User.Create("Léa");
        var manon = User.Create("Manon");
        await SaveAsync(lea, manon, Friendship.Request(lea.Id, manon.Id, Now));

        await Assert.ThrowsAsync<DbUpdateException>(() => SaveAsync(Friendship.Request(lea.Id, manon.Id, Now)));
    }

    private Task SaveAsync(params object[] entities) => database.SaveAsync(entities);

    private async Task<(User User, Book Book)> CreateUserAndBookAsync()
    {
        var user = User.Create("Léa");
        var book = Book.Create("L'Écume des jours", ["Boris Vian"]);
        await SaveAsync(user, book);
        return (user, book);
    }
}
