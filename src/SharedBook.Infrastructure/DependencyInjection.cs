using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SharedBook.Infrastructure.Persistence;

namespace SharedBook.Infrastructure;

/// <summary>Enregistre les services de l'Infrastructure dans l'application.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Le nom de la base, tel que déclaré dans l'AppHost Aspire.
    /// Aspire fournit la chaîne de connexion correspondante à l'API au démarrage.
    /// </summary>
    public const string DatabaseName = "sharedbook";

    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        // Intégration Aspire : enregistre le DbContext, et ajoute au passage les nouvelles tentatives
        // en cas de coupure, les contrôles de santé et les traces des requêtes SQL.
        builder.AddSqlServerDbContext<SharedBookDbContext>(DatabaseName);
        return builder;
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
