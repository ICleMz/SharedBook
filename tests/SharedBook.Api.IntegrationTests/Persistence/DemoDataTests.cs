using Microsoft.EntityFrameworkCore;
using SharedBook.Application.Reactions;
using SharedBook.Domain.Accounts;
using SharedBook.Domain.Readings;
using SharedBook.Infrastructure.Persistence;
using SharedBook.Infrastructure.Persistence.Repositories;

namespace SharedBook.Api.IntegrationTests.Persistence;

/// <summary>Les données de démonstration, chargées dans une base à part : elles doivent respecter les règles de l'app.</summary>
[Collection(DatabaseCollection.Name)]
public sealed class DemoDataTests(SqlServerFixture database)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 16, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task DemoData_IsLoadedOnce_AndLeaDiscoversHerFriendsReactions()
    {
        var databaseName = $"demo-{Guid.NewGuid():N}";
        await using (var dbContext = database.CreateDbContext(databaseName))
        {
            await dbContext.Database.MigrateAsync(Cancellation);
            await DemoData.SeedAsync(dbContext, Now, Cancellation);
        }

        // Un deuxième lancement ne recharge rien.
        await using (var dbContext = database.CreateDbContext(databaseName))
        {
            await DemoData.SeedAsync(dbContext, Now, Cancellation);
            Assert.Equal(4, await dbContext.Users.CountAsync(Cancellation));
        }

        // Léa a fini le chapitre 7 des Misérables : elle y voit les réactions de Manon et de Chloé.
        await using (var dbContext = database.CreateDbContext(databaseName))
        {
            var leasLogin = await dbContext.ExternalLogins.SingleAsync(
                login => login.Provider == LoginProvider.Development && login.Subject == "léa", Cancellation);
            var miserables = await dbContext.Books.SingleAsync(book => book.Title == "Les Misérables", Cancellation);
            var handler = new GetChapterReactionsHandler(
                new ReadingRepository(dbContext),
                new FriendshipRepository(dbContext),
                new ReactionRepository(dbContext),
                new UserRepository(dbContext),
                new VoiceListenRepository(dbContext));

            var chapter7 = await handler.HandleAsync(new GetChapterReactionsQuery(leasLogin.UserId, miserables.Id, 7), Cancellation);
            var chapter8 = await handler.HandleAsync(new GetChapterReactionsQuery(leasLogin.UserId, miserables.Id, 8), Cancellation);

            string[] expectedAuthors = ["Chloé", "Manon"];
            Assert.Equal(expectedAuthors, chapter7.Select(reaction => reaction.AuthorName).Order());
            Assert.Empty(chapter8); // le chapitre 8 n'est pas fini : le moment magique l'attend

            // L'Étranger a trois notes : assez pour afficher sa moyenne.
            var stranger = await dbContext.Books.SingleAsync(book => book.Title == "L'Étranger", Cancellation);
            var ratings = await new ReadingRepository(dbContext).GetRatingSummariesAsync([stranger.Id], Cancellation);
            Assert.Equal(new RatingSummary(3, 4.0), ratings[stranger.Id]);

            await dbContext.Database.EnsureDeletedAsync(Cancellation);
        }
    }
}
