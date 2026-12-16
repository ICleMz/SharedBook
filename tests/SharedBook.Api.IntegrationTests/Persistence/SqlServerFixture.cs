using Microsoft.EntityFrameworkCore;
using SharedBook.Infrastructure.Persistence;
using Testcontainers.MsSql;

namespace SharedBook.Api.IntegrationTests.Persistence;

/// <summary>
/// Démarre un vrai SQL Server dans Docker et y applique les migrations.
/// C'est une « fixture » : xUnit la crée une seule fois pour tous les tests de la collection,
/// car démarrer SQL Server prend une vingtaine de secondes.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    // La même image que celle utilisée par Aspire : elle n'est téléchargée qu'une fois.
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    /// <summary>Crée un DbContext neuf, connecté à la base de test.</summary>
    public SharedBookDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<SharedBookDbContext>()
            .UseSqlServer(_container.GetConnectionString())
            .Options);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);

        // Les tests passent par les vraies migrations : si une migration est fausse, ils échouent.
        await using var dbContext = CreateDbContext();
        await dbContext.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

/// <summary>Les classes de tests marquées [Collection(DatabaseCollection.Name)] partagent le même SQL Server.</summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "Base de données";
}
