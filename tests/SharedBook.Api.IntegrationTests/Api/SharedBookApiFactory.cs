using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SharedBook.Application.Accounts;
using SharedBook.Application.Books;
using SharedBook.Domain.Accounts;
using SharedBook.Infrastructure.Authentication;

namespace SharedBook.Api.IntegrationTests.Api;

/// <summary>
/// Démarre la vraie API en mémoire (sans réseau), branchée sur la base et le stockage de test.
/// Les requêtes passent par tout le pipeline : authentification, endpoints, cas d'usage, base de données, stockage.
/// </summary>
public sealed class SharedBookApiFactory(string connectionString, string storageConnectionString) : WebApplicationFactory<Program>
{
    /// <summary>Une clé réservée aux tests. La vraie est générée par Aspire et n'est jamais dans le dépôt.</summary>
    public const string SigningKey = "cle-de-signature-reservee-aux-tests-d-integration";

    public FakeIdentityProvider Google { get; } = new(LoginProvider.Google);

    public FakeIdentityProvider Apple { get; } = new(LoginProvider.Apple);

    public FakeCatalog Catalog { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting($"ConnectionStrings:{Infrastructure.DependencyInjection.DatabaseName}", connectionString);
        builder.UseSetting($"ConnectionStrings:{Infrastructure.DependencyInjection.VoicesContainerName}", storageConnectionString);
        builder.UseSetting($"{AccessTokenOptions.SectionName}:SigningKey", SigningKey);

        // Les requêtes SQL d'EF Core sont journalisées en détail : utile en développement, trop bavard dans les tests.
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Warning");

        // Seuls les services extérieurs sont remplacés (la connexion Google et Apple, les catalogues de livres) :
        // tout le reste est le vrai.
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IIdTokenValidator>();
            services.AddSingleton<IIdTokenValidator>(Google);
            services.AddSingleton<IIdTokenValidator>(Apple);
            services.AddSingleton<IIdTokenValidator, DevelopmentIdTokenValidator>();

            services.RemoveAll<IBookCatalog>();
            services.AddSingleton<IBookCatalog>(Catalog);
        });
    }
}
