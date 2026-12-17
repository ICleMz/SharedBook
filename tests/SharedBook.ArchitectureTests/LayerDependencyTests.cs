using System.Reflection;

namespace SharedBook.ArchitectureTests;

/// <summary>
/// Vérifie que les dépendances entre couches respectent la Clean Architecture :
/// elles pointent toujours vers le Domain, jamais l'inverse.
/// </summary>
public sealed class LayerDependencyTests
{
    public static TheoryData<string, string> ForbiddenDependencies => new()
    {
        // Le Domain ne dépend de rien.
        { "SharedBook.Domain", "SharedBook.Application" },
        { "SharedBook.Domain", "SharedBook.Infrastructure" },
        { "SharedBook.Domain", "SharedBook.Api" },
        { "SharedBook.Domain", "SharedBook.Contracts" },

        // L'Application ne connaît ni la technique (Infrastructure) ni le HTTP (Api, Contracts).
        { "SharedBook.Application", "SharedBook.Infrastructure" },
        { "SharedBook.Application", "SharedBook.Api" },
        { "SharedBook.Application", "SharedBook.Contracts" },

        // L'Application ne connaît pas EF Core : elle passe par ses propres interfaces (dépôts, unité de travail).
        { "SharedBook.Application", "Microsoft.EntityFrameworkCore" },

        // L'Infrastructure ne connaît pas le HTTP.
        { "SharedBook.Infrastructure", "SharedBook.Api" },

        // Les objets d'échange sont partagés avec l'app : ils ne doivent rien embarquer du serveur.
        { "SharedBook.Contracts", "SharedBook.Domain" },
        { "SharedBook.Contracts", "SharedBook.Application" },

        // Le cœur de l'app mobile ne parle à l'API qu'à travers les objets d'échange, et reste testable sans MAUI.
        { "SharedBook.Mobile.Core", "SharedBook.Domain" },
        { "SharedBook.Mobile.Core", "SharedBook.Application" },
        { "SharedBook.Mobile.Core", "Microsoft.Maui.Controls" },
    };

    [Theory]
    [MemberData(nameof(ForbiddenDependencies))]
    public void Layer_ShouldNotDependOn(string layer, string forbiddenDependency)
    {
        var references = Assembly.Load(layer)
            .GetReferencedAssemblies()
            .Select(reference => reference.Name);

        Assert.DoesNotContain(forbiddenDependency, references);
    }

    [Fact]
    public void Domain_ShouldOnlyDependOnTheDotNetBaseLibrary()
    {
        // Le Domain ne doit dépendre d'aucun package externe (EF Core, ASP.NET…) : que du .NET de base.
        var externalReferences = Assembly.Load("SharedBook.Domain")
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .Where(name => !name.StartsWith("System", StringComparison.Ordinal) && name != "netstandard");

        Assert.Empty(externalReferences);
    }
}
