using Microsoft.Extensions.DependencyInjection;
using SharedBook.Api.IntegrationTests.Persistence;
using SharedBook.Application.Readings;

namespace SharedBook.Api.IntegrationTests.UseCases;

/// <summary>
/// Un gestionnaire oublié dans AddApplication ne se verrait qu'au premier appel de l'API.
/// Ce test le détecte tout de suite : chaque gestionnaire de l'Application doit pouvoir être construit.
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class ServiceRegistrationTests(SqlServerFixture database)
{
    // Tous les gestionnaires de cas d'usage, trouvés par réflexion : un nouveau cas d'usage est testé d'office.
    public static TheoryData<Type> Handlers()
    {
        var handlers = new TheoryData<Type>();
        foreach (var type in typeof(StartReadingHandler).Assembly.GetExportedTypes()
                     .Where(type => type.Name.EndsWith("Handler", StringComparison.Ordinal)))
        {
            handlers.Add(type);
        }

        return handlers;
    }

    [Theory]
    [MemberData(nameof(Handlers))]
    public async Task EveryHandler_IsRegistered(Type handlerType)
    {
        await using var scope = database.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetService(handlerType));
    }
}
