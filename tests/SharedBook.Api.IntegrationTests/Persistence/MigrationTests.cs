using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SharedBook.Domain.Books;
using SharedBook.Domain.Readings;
using SharedBook.Domain.Users;

namespace SharedBook.Api.IntegrationTests.Persistence;

/// <summary>
/// Les migrations qui contiennent du SQL écrit à la main sont testées sur une base à part,
/// remplie comme elle l'était avant la migration.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class MigrationTests(SqlServerFixture database)
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AddFriendCodes_GivesEachExistingUserTheirOwnValidCode()
    {
        await using var dbContext = database.CreateDbContext($"migration-{Guid.NewGuid():N}");
        var migrator = dbContext.GetService<IMigrator>();

        // La base telle qu'elle était juste avant les codes amis, avec deux lecteurs déjà inscrits.
        await migrator.MigrateAsync("AddAccounts", Cancellation);
        await dbContext.Database.ExecuteSqlRawAsync(
            "INSERT INTO [Users] ([Id], [DisplayName], [DefaultVisibility]) VALUES (NEWID(), N'Léa', 'Friends'), (NEWID(), N'Manon', 'Friends')",
            Cancellation);

        await migrator.MigrateAsync(cancellationToken: Cancellation);

        var codes = await dbContext.Database
            .SqlQueryRaw<string>("SELECT [FriendCode] AS [Value] FROM [Users]")
            .ToListAsync(Cancellation);
        Assert.Equal(2, codes.Count);
        Assert.All(codes, code => Assert.True(FriendCode.TryParse(code, out var parsed) && parsed.Value == code));
        Assert.NotEqual(codes[0], codes[1]);

        await dbContext.Database.EnsureDeletedAsync(Cancellation);
    }

    [Fact]
    public async Task AddReadingModes_PutsExistingReadersAndReadingsInLandmarks()
    {
        await using var dbContext = database.CreateDbContext($"migration-{Guid.NewGuid():N}");
        var migrator = dbContext.GetService<IMigrator>();

        // La base telle qu'elle était juste avant les modes de lecture : un lecteur, un livre, une lecture.
        await migrator.MigrateAsync("AddFriendCodes", Cancellation);
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            DECLARE @user uniqueidentifier = NEWID(), @book uniqueidentifier = NEWID();
            INSERT INTO [Users] ([Id], [DisplayName], [DefaultVisibility], [FriendCode]) VALUES (@user, N'Léa', 'Friends', 'K7QM-4XPA');
            INSERT INTO [Books] ([Id], [Title], [Authors]) VALUES (@book, N'Bel-Ami', N'["Guy de Maupassant"]');
            INSERT INTO [Readings] ([Id], [UserId], [BookId], [StartedAt], [LastFinishedChapter]) VALUES (NEWID(), @user, @book, SYSDATETIMEOFFSET(), 2);
            """,
            Cancellation);

        await migrator.MigrateAsync(cancellationToken: Cancellation);

        // Relues par EF : les valeurs écrites par la migration doivent correspondre à un mode connu.
        var user = await dbContext.Set<User>().SingleAsync(Cancellation);
        var reading = await dbContext.Set<Reading>().SingleAsync(Cancellation);
        Assert.Equal(ReadingMode.Landmarks, user.DefaultReadingMode);
        Assert.Equal(ReadingMode.Landmarks, reading.Mode);

        await dbContext.Database.EnsureDeletedAsync(Cancellation);
    }

    [Fact]
    public async Task AddBookEditions_KeepsEachIsbnAsTheFirstEditionOfItsBook()
    {
        await using var dbContext = database.CreateDbContext($"migration-{Guid.NewGuid():N}");
        var migrator = dbContext.GetService<IMigrator>();

        // La base telle qu'elle était juste avant les éditions : un livre avec son ISBN, un autre sans.
        await migrator.MigrateAsync("AddReadingModes", Cancellation);
        await dbContext.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO [Books] ([Id], [Title], [Authors], [Isbn]) VALUES (NEWID(), N'L''Étranger', N'["Albert Camus"]', '9782070360024');
            INSERT INTO [Books] ([Id], [Title], [Authors], [Isbn]) VALUES (NEWID(), N'Bel-Ami', N'["Guy de Maupassant"]', NULL);
            """,
            Cancellation);

        await migrator.MigrateAsync(cancellationToken: Cancellation);

        var books = await dbContext.Set<Book>().OrderBy(book => book.Title).ToListAsync(Cancellation);
        Assert.Empty(books[0].Editions);                                        // Bel-Ami
        Assert.Equal([new Edition(Isbn.Parse("9782070360024"))], books[1].Editions); // L'Étranger
        Assert.All(books, book => Assert.Null(book.WorkKey));

        await dbContext.Database.EnsureDeletedAsync(Cancellation);
    }
}
