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

        // L'Infrastructure ne connaît pas le HTTP.
        { "SharedBook.Infrastructure", "SharedBook.Api" },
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
}
