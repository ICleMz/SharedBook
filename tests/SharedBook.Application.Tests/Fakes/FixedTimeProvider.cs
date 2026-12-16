namespace SharedBook.Application.Tests.Fakes;

/// <summary>Une horloge arrêtée : elle donne toujours la même heure, ce qui rend les tests reproductibles.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
