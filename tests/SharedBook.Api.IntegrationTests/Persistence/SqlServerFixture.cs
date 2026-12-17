using Azure.Storage.Blobs;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SharedBook.Api.IntegrationTests.Api;
using SharedBook.Application;
using SharedBook.Infrastructure;
using SharedBook.Infrastructure.Authentication;
using SharedBook.Infrastructure.Persistence;
using Testcontainers.Azurite;
using Testcontainers.MsSql;

namespace SharedBook.Api.IntegrationTests.Persistence;

/// <summary>
/// Démarre un vrai SQL Server dans Docker et y applique les migrations, ainsi que l'émulateur du stockage Azure
/// (Azurite) qui garde les vocaux. C'est une « fixture » : xUnit la crée une seule fois pour tous les tests
/// de la collection, car démarrer SQL Server prend une vingtaine de secondes.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    // La même image que celle utilisée par Aspire : elle n'est téléchargée qu'une fois.
    private readonly MsSqlContainer _container =
        new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    // La même version qu'Aspire. Le client Azure peut être plus récent que l'émulateur : on ne vérifie pas la version d'API.
    private readonly AzuriteContainer _storage =
        new AzuriteBuilder("mcr.microsoft.com/azure-storage/azurite:3.37.0")
            .WithCommand("--skipApiVersionCheck")
            .Build();

    private ServiceProvider? _services;
    private SharedBookApiFactory? _api;

    // Testcontainers donne une connexion à la base système « master » : on utilise plutôt une base dédiée.
    private string ConnectionString =>
        new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = Infrastructure.DependencyInjection.DatabaseName,
        }.ConnectionString;

    private ServiceProvider Services =>
        _services ?? throw new InvalidOperationException("La fixture n'a pas encore été initialisée.");

    private SharedBookApiFactory Api =>
        _api ?? throw new InvalidOperationException("La fixture n'a pas encore été initialisée.");

    /// <summary>Le faux Google utilisé par l'API de test.</summary>
    public FakeIdentityProvider Google => Api.Google;

    /// <summary>Le faux Apple utilisé par l'API de test.</summary>
    public FakeIdentityProvider Apple => Api.Apple;

    /// <summary>Le faux catalogue de livres utilisé par l'API de test.</summary>
    public FakeCatalog Catalog => Api.Catalog;

    /// <summary>Le conteneur des vocaux dans l'émulateur de stockage, ou un autre conteneur si on le nomme.</summary>
    public BlobContainerClient CreateVoicesContainerClient(string containerName = Infrastructure.DependencyInjection.VoicesContainerName) =>
        new(_storage.GetConnectionString(), containerName);

    /// <summary>Un client HTTP qui appelle l'API démarrée en mémoire.</summary>
    public HttpClient CreateApiClient() => Api.CreateClient();

    /// <summary>Crée un DbContext neuf, connecté à la base de test.</summary>
    public SharedBookDbContext CreateDbContext() => CreateDbContext(Infrastructure.DependencyInjection.DatabaseName);

    /// <summary>Crée un DbContext connecté à une autre base du même serveur (pour tester les migrations, par exemple).</summary>
    public SharedBookDbContext CreateDbContext(string databaseName) =>
        new(new DbContextOptionsBuilder<SharedBookDbContext>()
            .UseSqlServer(new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = databaseName }.ConnectionString)
            .Options);

    /// <summary>Enregistre ces entités directement en base, pour préparer un test.</summary>
    public async Task SaveAsync(params object[] entities)
    {
        await using var dbContext = CreateDbContext();
        dbContext.AddRange(entities);
        await dbContext.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>
    /// Ouvre une « portée » d'injection de dépendances : l'équivalent d'une requête HTTP,
    /// avec son propre DbContext.
    /// </summary>
    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    /// <summary>Exécute un cas d'usage comme le fera l'API : dans sa propre portée, avec les vrais services.</summary>
    public async Task<TResult> RunAsync<THandler, TResult>(Func<THandler, Task<TResult>> useCase)
        where THandler : notnull
    {
        await using var scope = CreateScope();
        return await useCase(scope.ServiceProvider.GetRequiredService<THandler>());
    }

    /// <inheritdoc cref="RunAsync{THandler, TResult}"/>
    public async Task RunAsync<THandler>(Func<THandler, Task> useCase)
        where THandler : notnull
    {
        await using var scope = CreateScope();
        await useCase(scope.ServiceProvider.GetRequiredService<THandler>());
    }

    public async ValueTask InitializeAsync()
    {
        // Les deux conteneurs démarrent en même temps.
        await Task.WhenAll(
            _container.StartAsync(TestContext.Current.CancellationToken),
            _storage.StartAsync(TestContext.Current.CancellationToken));

        // Comme Aspire en local (et le déploiement sur Azure), on crée le conteneur des vocaux avant de démarrer l'API :
        // son contrôle de santé le vérifie.
        await CreateVoicesContainerClient().CreateIfNotExistsAsync(cancellationToken: TestContext.Current.CancellationToken);

        // Les tests passent par les vraies migrations : si une migration est fausse, ils échouent.
        await using (var dbContext = CreateDbContext())
        {
            await dbContext.Database.MigrateAsync(TestContext.Current.CancellationToken);
        }

        // Les mêmes enregistrements que dans Program.cs, sans la partie HTTP.
        var builder = Host.CreateEmptyApplicationBuilder(settings: null);
        builder.Configuration[$"ConnectionStrings:{Infrastructure.DependencyInjection.DatabaseName}"] = ConnectionString;
        builder.Configuration[$"ConnectionStrings:{Infrastructure.DependencyInjection.VoicesContainerName}"] = _storage.GetConnectionString();
        builder.Configuration[$"{AccessTokenOptions.SectionName}:SigningKey"] = SharedBookApiFactory.SigningKey;
        builder.Services.AddApplication();
        builder.AddInfrastructure();

        // ValidateOnBuild vérifie dès maintenant que chaque service enregistré peut être construit.
        _services = builder.Services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        // L'API complète, démarrée en mémoire pour les tests HTTP.
        _api = new SharedBookApiFactory(ConnectionString, _storage.GetConnectionString());
    }

    public async ValueTask DisposeAsync()
    {
        if (_api is not null)
        {
            await _api.DisposeAsync();
        }

        if (_services is not null)
        {
            await _services.DisposeAsync();
        }

        await _container.DisposeAsync();
        await _storage.DisposeAsync();
    }
}

/// <summary>Les classes de tests marquées [Collection(DatabaseCollection.Name)] partagent le même SQL Server.</summary>
[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "Base de données";
}
