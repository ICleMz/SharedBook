using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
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
}
