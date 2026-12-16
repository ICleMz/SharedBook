using ContractEmotion = SharedBook.Contracts.Reactions.Emotion;
using ContractVisibility = SharedBook.Contracts.Reactions.ReactionVisibility;
using DomainEmotion = SharedBook.Domain.Reactions.Emotion;
using DomainVisibility = SharedBook.Domain.Reactions.ReactionVisibility;

namespace SharedBook.ArchitectureTests;

/// <summary>
/// Les objets d'échange (Contracts) copient certaines énumérations du Domain, et l'API passe de l'une à l'autre par le nom.
/// Si on ajoute une émotion d'un côté en oubliant l'autre, ces tests le signalent.
/// </summary>
public sealed class ContractConsistencyTests
{
    [Fact]
    public void Emotions_MatchTheDomain() =>
        Assert.Equal(Enum.GetNames<DomainEmotion>(), Enum.GetNames<ContractEmotion>());

    [Fact]
    public void Visibilities_MatchTheDomain() =>
        Assert.Equal(Enum.GetNames<DomainVisibility>(), Enum.GetNames<ContractVisibility>());
}
