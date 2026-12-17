using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using SharedBook.Application.Accounts;
using SharedBook.Application.Books;
using SharedBook.Application.Common;
using SharedBook.Application.Friendships;
using SharedBook.Application.Reactions;
using SharedBook.Application.Readings;
using SharedBook.Application.Users;
using SharedBook.Domain.Accounts;
using SharedBook.Infrastructure.Authentication;
using SharedBook.Infrastructure.Catalog;
using SharedBook.Infrastructure.Persistence;
using SharedBook.Infrastructure.Persistence.Repositories;
using SharedBook.Infrastructure.Voices;

namespace SharedBook.Infrastructure;

/// <summary>Enregistre les services de l'Infrastructure dans l'application.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Le nom de la base, tel que déclaré dans l'AppHost Aspire.
    /// Aspire fournit la chaîne de connexion correspondante à l'API au démarrage.
    /// </summary>
    public const string DatabaseName = "sharedbook";

    /// <summary>
    /// Le conteneur des vocaux dans Azure Blob Storage, tel que déclaré dans l'AppHost Aspire
    /// (c'est aussi le nom de sa chaîne de connexion).
    /// </summary>
    public const string VoicesContainerName = "voices";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        // Intégration Aspire : enregistre le DbContext, et ajoute au passage les nouvelles tentatives
        // en cas de coupure, les contrôles de santé et les traces des requêtes SQL.
        builder.AddSqlServerDbContext<SharedBookDbContext>(DatabaseName);

        // Les implémentations des interfaces déclarées par l'Application.
        // Toutes partagent le même DbContext le temps d'une requête : un seul SaveChanges enregistre tout.
        builder.Services.AddScoped<IUnitOfWork>(services => services.GetRequiredService<SharedBookDbContext>());
        builder.Services.AddScoped<IUserRepository, UserRepository>();
        builder.Services.AddScoped<IBookRepository, BookRepository>();
        builder.Services.AddScoped<IReadingRepository, ReadingRepository>();
        builder.Services.AddScoped<IReactionRepository, ReactionRepository>();
        builder.Services.AddScoped<IVoiceListenRepository, VoiceListenRepository>();
        builder.Services.AddScoped<IFriendshipRepository, FriendshipRepository>();
        builder.Services.AddScoped<IExternalLoginRepository, ExternalLoginRepository>();
        builder.Services.AddScoped<ISessionRepository, SessionRepository>();

        builder.AddAuthenticationServices();
        builder.AddCatalogServices();
        builder.AddVoiceServices();

        return builder;
    }

    private static void AddVoiceServices(this IHostApplicationBuilder builder)
    {
        // Intégration Aspire : le client du conteneur des vocaux, avec nouvelles tentatives, contrôle de santé et traces.
        // La chaîne de connexion d'Aspire nomme déjà le conteneur ; une chaîne qui ne vise que le compte (celle des tests) prend « voices ».
        builder.AddAzureBlobContainerClient(
            VoicesContainerName,
            settings => settings.BlobContainerName ??= VoicesContainerName);

        builder.Services.AddSingleton<IVoiceStore, BlobVoiceStore>();
        builder.Services.AddSingleton<IVoiceRecordingReader, Mp4VoiceRecordingReader>();
    }

    private static void AddCatalogServices(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOptions<CatalogOptions>().BindConfiguration(CatalogOptions.SectionName);

        // Des clients HTTP « typés » : IHttpClientFactory gère leurs connexions, et Aspire (ServiceDefaults)
        // leur ajoute nouvelles tentatives et coupe-circuit. Au-delà de 10 secondes, on passe au catalogue suivant.
        builder.Services.AddHttpClient<GoogleBooksSource>(client =>
        {
            client.BaseAddress = new Uri(GoogleBooksSource.BaseAddress);
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        builder.Services.AddHttpClient<OpenLibrarySource>(client =>
        {
            client.BaseAddress = new Uri(OpenLibrarySource.BaseAddress);
            client.Timeout = TimeSpan.FromSeconds(10);
            // Open Library demande aux applications de se présenter.
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SharedBook/1.0");
        });

        // L'ordre d'enregistrement est l'ordre d'interrogation : Google Books d'abord, Open Library en secours.
        builder.Services.AddScoped<IBookCatalogSource>(services => services.GetRequiredService<GoogleBooksSource>());
        builder.Services.AddScoped<IBookCatalogSource>(services => services.GetRequiredService<OpenLibrarySource>());
        builder.Services.AddScoped<IBookCatalog, FallbackBookCatalog>();
    }

    private static void AddAuthenticationServices(this IHostApplicationBuilder builder)
    {
        // Les jetons de l'API. Sans clé de signature valable, l'API refuse de démarrer : mieux vaut le savoir tout de suite.
        builder.Services.AddOptions<AccessTokenOptions>()
            .BindConfiguration(AccessTokenOptions.SectionName)
            .Validate(
                options => Encoding.UTF8.GetByteCount(options.SigningKey) >= AccessTokenOptions.MinimumSigningKeyBytes,
                $"{AccessTokenOptions.SectionName}:SigningKey doit faire au moins {AccessTokenOptions.MinimumSigningKeyBytes} octets.")
            .ValidateOnStart();
        builder.Services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();

        // La connexion de développement (par simple nom) n'existe que sur le PC du développeur.
        if (builder.Environment.IsDevelopment())
        {
            builder.Services.AddSingleton<IIdTokenValidator, DevelopmentIdTokenValidator>();
        }

        // Google et Apple suivent la même norme (OpenID Connect) : le même vérificateur, deux réglages.
        // Un seul objet par fournisseur pour toute l'application, qui garde ses clés en cache.
        builder.Services.AddOptions<GoogleAuthenticationOptions>().BindConfiguration(GoogleAuthenticationOptions.SectionName);
        builder.Services.AddSingleton<IIdTokenValidator>(services => CreateValidator(
            LoginProvider.Google,
            GoogleAuthenticationOptions.MetadataAddress,
            GoogleAuthenticationOptions.Issuers,
            services.GetRequiredService<IOptions<GoogleAuthenticationOptions>>().Value.ClientIds));

        builder.Services.AddOptions<AppleAuthenticationOptions>().BindConfiguration(AppleAuthenticationOptions.SectionName);
        builder.Services.AddSingleton<IIdTokenValidator>(services => CreateValidator(
            LoginProvider.Apple,
            AppleAuthenticationOptions.MetadataAddress,
            AppleAuthenticationOptions.Issuers,
            services.GetRequiredService<IOptions<AppleAuthenticationOptions>>().Value.ClientIds));
    }

    private static OpenIdConnectIdTokenValidator CreateValidator(
        LoginProvider provider,
        string metadataAddress,
        IReadOnlyList<string> issuers,
        IReadOnlyList<string> clientIds) =>
        new(
            provider,
            new ConfigurationManager<OpenIdConnectConfiguration>(metadataAddress, new OpenIdConnectConfigurationRetriever()),
            issuers,
            clientIds);

    /// <summary>Charge les données de démonstration (voir DemoData), si ce n'est pas déjà fait.</summary>
    public static async Task SeedDemoDataAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SharedBookDbContext>();
        var now = scope.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow();
        await DemoData.SeedAsync(dbContext, now, cancellationToken);
    }

    /// <summary>
    /// Applique les migrations en attente. Pratique en développement ; en production,
    /// on préférera appliquer les migrations lors du déploiement.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<SharedBookDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);
    }
}
