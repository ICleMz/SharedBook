using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SharedBook.Infrastructure.Persistence;

/// <summary>
/// Utilisée uniquement par l'outil <c>dotnet ef</c> pour générer les migrations.
/// Générer une migration compare le modèle au code : aucune connexion à la base n'est ouverte.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<SharedBookDbContext>
{
    public SharedBookDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SharedBookDbContext>()
            .UseSqlServer("Server=localhost;Database=SharedBook;Integrated Security=true;TrustServerCertificate=true")
            .Options;

        return new SharedBookDbContext(options);
    }
}
